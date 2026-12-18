using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace AceleradorBust.Core;

/// <summary>
/// Implementación real del sistema de archivos local.
/// </summary>
public sealed class LocalFileSystem : IFileSystem
{
    public bool FileExists(string path) => File.Exists(path);

    public string ReadAllText(string path) => File.ReadAllText(path, Encoding.UTF8);

    public void WriteAllText(string path, string content)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, content, Encoding.UTF8);
    }
}

/// <summary>
/// Ejecuta powercfg.exe de Windows sin abrir ventana de consola.
/// </summary>
public sealed class WindowsPowerCfgRunner : IPowerCfgRunner
{
    public string ListPlansRaw() => RunPowerCfg("/list").Output;

    public string GetActiveSchemeRaw() => RunPowerCfg("/getactivescheme").Output;

    public bool SetActiveScheme(string guid, out string? error)
    {
        var (exitCode, output) = RunPowerCfg($"/setactive {guid}");
        if (exitCode == 0)
        {
            error = null;
            return true;
        }

        error = string.IsNullOrWhiteSpace(output) ? $"powercfg devolvió código {exitCode}." : output.Trim();
        return false;
    }

    private static (int ExitCode, string Output) RunPowerCfg(string arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "powercfg.exe",
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("No se pudo iniciar powercfg.exe.");

        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        return (process.ExitCode, string.IsNullOrWhiteSpace(stdout) ? stderr : stdout);
    }
}

/// <summary>
/// Gestiona procesos reales de Windows usando System.Diagnostics.Process.
/// </summary>
public sealed class WindowsProcessGateway : IProcessGateway
{
    public IReadOnlyList<int> FindRunningProcessIds(string executablePath)
    {
        var normalizedTarget = Path.GetFullPath(executablePath);
        var targetName = Path.GetFileNameWithoutExtension(normalizedTarget);
        var pids = new List<int>();

        foreach (var process in Process.GetProcessesByName(targetName))
        {
            try
            {
                var modulePath = process.MainModule?.FileName;
                if (modulePath is not null &&
                    string.Equals(Path.GetFullPath(modulePath), normalizedTarget, StringComparison.OrdinalIgnoreCase))
                {
                    pids.Add(process.Id);
                }
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                // Un proceso protegido (por ejemplo anti-cheat) puede negar acceso a MainModule;
                // si coincide el nombre del ejecutable, lo incluimos para intentar adjuntarnos o reportar permisos.
                pids.Add(process.Id);
            }
            finally
            {
                process.Dispose();
            }
        }

        return pids;
    }

    public int StartProcess(string executablePath)
    {
        var workingDirectory = Path.GetDirectoryName(executablePath) ?? Environment.CurrentDirectory;
        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = workingDirectory,
            UseShellExecute = true
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"No se pudo lanzar el proceso '{executablePath}'.");

        return process.Id;
    }

    public bool TrySetPriority(int processId, ProcessPriorityClass priority, out string? error)
    {
        var safePriority = BoostSessionController.ClampAllowedPriority(priority);
        try
        {
            using var process = Process.GetProcessById(processId);
            process.PriorityClass = safePriority;
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException)
        {
            error = ex.Message;
            return false;
        }
    }

    public bool IsProcessRunning(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return false;
        }
    }

    public async Task WaitForExitAsync(int processId, CancellationToken cancellationToken)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ArgumentException)
        {
            // El proceso ya finalizó antes de iniciar la espera.
        }
    }
}
