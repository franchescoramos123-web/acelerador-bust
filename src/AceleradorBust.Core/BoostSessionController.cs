using System.Diagnostics;

namespace AceleradorBust.Core;

/// <summary>
/// Controla el ciclo de vida del Modo Boost para un único juego a la vez (R1-R6).
/// </summary>
public sealed class BoostSessionController : IDisposable
{
    private readonly GameCatalog _catalog;
    private readonly PowerPlanManager _powerPlanManager;
    private readonly IProcessGateway _processGateway;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private CancellationTokenSource? _monitorCts;
    private Task? _monitorTask;
    private BoostSessionStatus _status = BoostSessionStatus.Idle();
    private bool _disposed;

    public BoostSessionController(
        GameCatalog catalog,
        PowerPlanManager powerPlanManager,
        IProcessGateway processGateway)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _powerPlanManager = powerPlanManager ?? throw new ArgumentNullException(nameof(powerPlanManager));
        _processGateway = processGateway ?? throw new ArgumentNullException(nameof(processGateway));
    }

    public event EventHandler<BoostSessionStatus>? SessionChanged;

    public BoostSessionStatus CurrentStatus => _status;

    /// <summary>
    /// Normaliza la prioridad solicitada garantizando que nunca se use RealTime (R2).
    /// </summary>
    public static ProcessPriorityClass ClampAllowedPriority(ProcessPriorityClass requestedPriority) =>
        requestedPriority == ProcessPriorityClass.RealTime
            ? ProcessPriorityClass.High
            : requestedPriority;

    public async Task<OperationResult<BoostSessionStatus>> StartBoostAsync(
        GameEntry game,
        ProcessPriorityClass requestedPriority = ProcessPriorityClass.High)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(game);

        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_status.State is BoostState.Active or BoostState.PermissionWarning)
            {
                return new OperationResult<BoostSessionStatus>(
                    false,
                    $"Ya hay un juego activo en sesión ({_status.ActiveGame?.Name}). Detén el Boost actual antes de iniciar otro.",
                    _status);
            }

            var pathValidation = _catalog.ValidateExecutablePath(game.ExecutablePath);
            if (!pathValidation.Success || pathValidation.Value is null)
            {
                return new OperationResult<BoostSessionStatus>(false, pathValidation.Message, _status);
            }

            var normalizedGame = game with { ExecutablePath = pathValidation.Value.ExecutablePath };
            var safePriority = ClampAllowedPriority(requestedPriority);
            var warnings = new List<string>();

            var originalPlanGuid = _powerPlanManager.GetActivePlanGuid();
            string? appliedPlanGuid = null;

            var planResult = _powerPlanManager.ActivateBoostPlan(normalizedGame.PreferredPowerPlanGuid, originalPlanGuid);
            if (planResult.Success && planResult.Value is not null)
            {
                appliedPlanGuid = planResult.Value.Guid;
            }
            else
            {
                warnings.Add(planResult.Message);
            }

            int pid;
            try
            {
                var runningPids = _processGateway.FindRunningProcessIds(normalizedGame.ExecutablePath);
                pid = runningPids.Count > 0
                    ? runningPids[0]
                    : _processGateway.StartProcess(normalizedGame.ExecutablePath);
            }
            catch (Exception ex)
            {
                if (appliedPlanGuid is not null && !string.Equals(appliedPlanGuid, originalPlanGuid, StringComparison.OrdinalIgnoreCase))
                {
                    _powerPlanManager.RestorePlan(originalPlanGuid);
                }

                return new OperationResult<BoostSessionStatus>(
                    false,
                    $"No se pudo iniciar '{normalizedGame.Name}': {ex.Message}",
                    _status,
                    warnings);
            }

            ProcessPriorityClass? appliedPriority = null;
            var state = BoostState.Active;

            if (_processGateway.TrySetPriority(pid, safePriority, out var priorityError))
            {
                appliedPriority = safePriority;
            }
            else
            {
                state = BoostState.PermissionWarning;
                warnings.Add(
                    $"No se pudo elevar la prioridad del proceso (posible protección anti-cheat o permisos insuficientes): {priorityError ?? "Acceso denegado"}.");
            }

            _status = new BoostSessionStatus(
                state,
                normalizedGame,
                pid,
                originalPlanGuid,
                appliedPlanGuid,
                appliedPriority,
                warnings.AsReadOnly());

            StartProcessMonitor(pid);
            SessionChanged?.Invoke(this, _status);

            var summary = state == BoostState.Active
                ? $"Boost activo para '{normalizedGame.Name}'."
                : $"Sesión iniciada para '{normalizedGame.Name}' con advertencias.";

            return new OperationResult<BoostSessionStatus>(true, summary, _status, _status.Warnings);
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task<OperationResult<BoostSessionStatus>> StopBoostAsync() =>
        EndSessionInternalAsync(resetProcessPriority: true, finalState: BoostState.Idle);

    private async Task<OperationResult<BoostSessionStatus>> EndSessionInternalAsync(
        bool resetProcessPriority,
        BoostState finalState)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_status.State is BoostState.Idle or BoostState.Finished)
            {
                return new OperationResult<BoostSessionStatus>(true, "No hay ninguna sesión de Boost activa.", _status);
            }

            CancelMonitor();

            var warnings = new List<string>();
            var activePid = _status.ProcessId;

            if (resetProcessPriority &&
                activePid is int pid &&
                _status.AppliedPriority is not null &&
                _processGateway.IsProcessRunning(pid))
            {
                if (!_processGateway.TrySetPriority(pid, ProcessPriorityClass.Normal, out var error))
                {
                    warnings.Add($"No se pudo restablecer la prioridad a Normal: {error ?? "Acceso denegado"}.");
                }
            }

            if (_status.AppliedPowerPlanGuid is not null &&
                !string.Equals(_status.AppliedPowerPlanGuid, _status.OriginalPowerPlanGuid, StringComparison.OrdinalIgnoreCase))
            {
                var restoreResult = _powerPlanManager.RestorePlan(_status.OriginalPowerPlanGuid);
                if (!restoreResult.Success)
                {
                    warnings.Add(restoreResult.Message);
                }
            }

            var previousGame = _status.ActiveGame;
            _status = new BoostSessionStatus(
                finalState,
                finalState == BoostState.Finished ? previousGame : null,
                null,
                _status.OriginalPowerPlanGuid,
                null,
                null,
                warnings.AsReadOnly());

            SessionChanged?.Invoke(this, _status);

            return new OperationResult<BoostSessionStatus>(
                true,
                "Boost detenido y configuración restaurada.",
                _status,
                warnings.AsReadOnly());
        }
        finally
        {
            _gate.Release();
        }
    }

    private void StartProcessMonitor(int pid)
    {
        CancelMonitor();
        _monitorCts = new CancellationTokenSource();
        var token = _monitorCts.Token;

        _monitorTask = Task.Run(async () =>
        {
            try
            {
                await _processGateway.WaitForExitAsync(pid, token).ConfigureAwait(false);
                if (!token.IsCancellationRequested)
                {
                    await EndSessionInternalAsync(resetProcessPriority: false, finalState: BoostState.Finished)
                        .ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Monitoreo cancelado al detener manualmente el Boost.
            }
        }, CancellationToken.None);
    }

    private void CancelMonitor()
    {
        if (_monitorCts is not null)
        {
            _monitorCts.Cancel();
            _monitorCts.Dispose();
            _monitorCts = null;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_status.State is BoostState.Active or BoostState.PermissionWarning)
        {
            EndSessionInternalAsync(resetProcessPriority: true, finalState: BoostState.Idle)
                .GetAwaiter()
                .GetResult();
        }
        else
        {
            CancelMonitor();
        }

        _gate.Dispose();
    }
}
