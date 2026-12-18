using System.Text.Json;
using System.Text.Json.Serialization;
using AceleradorBust.Core;

namespace AceleradorBust.App;

/// <summary>
/// Mensajes intercambiados entre la interfaz WebView2 (JS) y el host nativo (C#).
/// </summary>
internal sealed record WebRequestMessage(
    string RequestId,
    string Action,
    JsonElement? Payload);

internal sealed record WebResponseMessage(
    string Type,
    string? RequestId,
    bool Ok,
    string Message,
    object? Data);

internal sealed record AppStateSnapshot(
    IReadOnlyList<GameEntry> Games,
    IReadOnlyList<PowerPlan> PowerPlans,
    string? ActivePowerPlanGuid,
    string? RecommendedPowerPlanGuid,
    BoostSessionDto Session);

internal sealed record BoostSessionDto(
    string State,
    GameEntry? ActiveGame,
    int? ProcessId,
    string? OriginalPowerPlanGuid,
    string? AppliedPowerPlanGuid,
    string? AppliedPriority,
    IReadOnlyList<string> Warnings)
{
    public static BoostSessionDto FromCore(BoostSessionStatus status) => new(
        status.State.ToString(),
        status.ActiveGame,
        status.ProcessId,
        status.OriginalPowerPlanGuid,
        status.AppliedPowerPlanGuid,
        status.AppliedPriority?.ToString(),
        status.Warnings);
}

internal static class BridgeJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
