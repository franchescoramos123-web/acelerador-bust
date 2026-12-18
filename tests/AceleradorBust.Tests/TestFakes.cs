using System.Diagnostics;
using AceleradorBust.Core;

namespace AceleradorBust.Tests;

internal sealed class FakeFileSystem : IFileSystem
{
    private readonly Dictionary<string, string> _files = new(StringComparer.OrdinalIgnoreCase);

    public void AddFile(string path, string content = "") =>
        _files[Path.GetFullPath(path)] = content;

    public bool FileExists(string path) =>
        _files.ContainsKey(Path.GetFullPath(path));

    public string ReadAllText(string path) =>
        _files[Path.GetFullPath(path)];

    public void WriteAllText(string path, string content) =>
        _files[Path.GetFullPath(path)] = content;
}

internal sealed class FakePowerCfgRunner : IPowerCfgRunner
{
    public string ListOutput { get; set; } = "";
    public string ActiveGuid { get; set; } = "";
    public List<string> ActivatedGuids { get; } = [];
    public bool FailSetActive { get; set; }

    public string ListPlansRaw() => ListOutput;

    public string GetActiveSchemeRaw() =>
        string.IsNullOrWhiteSpace(ActiveGuid)
            ? string.Empty
            : $"GUID de plan de energía: {ActiveGuid}  (Active)";

    public bool SetActiveScheme(string guid, out string? error)
    {
        if (FailSetActive)
        {
            error = "Error simulado al cambiar plan.";
            return false;
        }

        ActiveGuid = guid;
        ActivatedGuids.Add(guid);
        error = null;
        return true;
    }
}

internal sealed class FakeProcessGateway : IProcessGateway
{
    private readonly Dictionary<int, TaskCompletionSource> _running = [];
    private int _nextPid = 1000;

    public List<int> AlreadyRunningPids { get; } = [];
    public List<(int Pid, ProcessPriorityClass Priority)> PriorityHistory { get; } = [];
    public bool DenyPriorityChange { get; set; }
    public int StartCallCount { get; private set; }

    public IReadOnlyList<int> FindRunningProcessIds(string executablePath) =>
        AlreadyRunningPids.ToArray();

    public int StartProcess(string executablePath)
    {
        StartCallCount++;
        var pid = _nextPid++;
        _running[pid] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        return pid;
    }

    public void RegisterExistingProcess(int pid)
    {
        AlreadyRunningPids.Add(pid);
        _running[pid] = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public void SimulateProcessExit(int pid)
    {
        if (_running.Remove(pid, out var tcs))
        {
            tcs.TrySetResult();
        }
    }

    public bool TrySetPriority(int processId, ProcessPriorityClass priority, out string? error)
    {
        if (DenyPriorityChange)
        {
            error = "Acceso denegado (anti-cheat simulado).";
            return false;
        }

        PriorityHistory.Add((processId, priority));
        error = null;
        return true;
    }

    public bool IsProcessRunning(int processId) => _running.ContainsKey(processId);

    public async Task WaitForExitAsync(int processId, CancellationToken cancellationToken)
    {
        if (!_running.TryGetValue(processId, out var tcs))
        {
            return;
        }

        await tcs.Task.WaitAsync(cancellationToken);
    }
}
