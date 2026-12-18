using System.Diagnostics;

namespace AceleradorBust.Core;

/// <summary>
/// Representa un juego registrado en el catálogo local de Acelerador Bust.
/// </summary>
public sealed record GameEntry(
    string Id,
    string Name,
    string ExecutablePath,
    string? PreferredPowerPlanGuid = null);

/// <summary>
/// Representa un plan de energía disponible en Windows.
/// </summary>
public sealed record PowerPlan(
    string Guid,
    string Name,
    bool IsActive);

/// <summary>
/// Estados posibles de una sesión de Boost.
/// </summary>
public enum BoostState
{
    Idle,
    Active,
    PermissionWarning,
    Finished
}

/// <summary>
/// Estado actual de la sesión enfocada de Acelerador Bust.
/// </summary>
public sealed record BoostSessionStatus(
    BoostState State,
    GameEntry? ActiveGame,
    int? ProcessId,
    string? OriginalPowerPlanGuid,
    string? AppliedPowerPlanGuid,
    ProcessPriorityClass? AppliedPriority,
    IReadOnlyList<string> Warnings)
{
    public static BoostSessionStatus Idle() => new(
        BoostState.Idle,
        null,
        null,
        null,
        null,
        null,
        Array.Empty<string>());
}

/// <summary>
/// Resultado estándar de operaciones del catálogo o del controlador de Boost.
/// </summary>
public sealed record OperationResult<T>(
    bool Success,
    string Message,
    T? Value = default,
    IReadOnlyList<string>? Warnings = null)
{
    public IReadOnlyList<string> SafeWarnings => Warnings ?? Array.Empty<string>();
}
