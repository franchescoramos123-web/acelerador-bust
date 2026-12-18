using System.Diagnostics;

namespace AceleradorBust.Core;

/// <summary>
/// Abstracción mínima del sistema de archivos para facilitar pruebas reproducibles.
/// </summary>
public interface IFileSystem
{
    bool FileExists(string path);
    string ReadAllText(string path);
    void WriteAllText(string path, string content);
}

/// <summary>
/// Abstracción para consultar y cambiar planes de energía mediante powercfg.
/// </summary>
public interface IPowerCfgRunner
{
    string ListPlansRaw();
    string GetActiveSchemeRaw();
    bool SetActiveScheme(string guid, out string? error);
}

/// <summary>
/// Abstracción para iniciar, ubicar, monitorear y ajustar prioridad de procesos Windows.
/// </summary>
public interface IProcessGateway
{
    IReadOnlyList<int> FindRunningProcessIds(string executablePath);
    int StartProcess(string executablePath);
    bool TrySetPriority(int processId, ProcessPriorityClass priority, out string? error);
    bool IsProcessRunning(int processId);
    Task WaitForExitAsync(int processId, CancellationToken cancellationToken);
}
