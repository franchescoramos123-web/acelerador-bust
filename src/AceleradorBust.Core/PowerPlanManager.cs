using System.Text.RegularExpressions;

namespace AceleradorBust.Core;

/// <summary>
/// Consulta, detecta y restaura planes de energía de Windows mediante powercfg (R3, R6).
/// </summary>
public sealed partial class PowerPlanManager
{
    public const string ClassicHighPerformanceGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    public const string UltimatePerformanceGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";

    private static readonly (string Keyword, int Score)[] PerformanceKeywords =
    [
        ("ultimate performance", 100),
        ("máximo rendimiento", 100),
        ("maximo rendimiento", 100),
        ("high performance", 90),
        ("alto rendimiento", 90),
        ("performance", 80),
        ("rendimiento", 80),
        ("turbo", 70),
        ("gaming", 65),
        ("gamer", 65)
    ];

    private static readonly string[] ExcludedKeywords =
    [
        "balanced",
        "equilibrado",
        "balance",
        "power saver",
        "economizador",
        "ahorro",
        "quiet",
        "silencioso"
    ];

    private readonly IPowerCfgRunner _runner;

    public PowerPlanManager(IPowerCfgRunner runner)
    {
        _runner = runner ?? throw new ArgumentNullException(nameof(runner));
    }

    public IReadOnlyList<PowerPlan> ListPlans()
    {
        var raw = _runner.ListPlansRaw();
        return ParsePlans(raw);
    }

    public string? GetActivePlanGuid()
    {
        var raw = _runner.GetActiveSchemeRaw();
        var match = GuidRegex().Match(raw);
        if (match.Success)
        {
            return match.Groups[1].Value.ToLowerInvariant();
        }

        return ListPlans().FirstOrDefault(p => p.IsActive)?.Guid;
    }

    public PowerPlan? SelectPerformancePlan(IReadOnlyList<PowerPlan> plans, string? preferredGuid = null)
    {
        if (plans.Count == 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(preferredGuid))
        {
            var explicitPlan = plans.FirstOrDefault(p =>
                string.Equals(p.Guid, preferredGuid.Trim(), StringComparison.OrdinalIgnoreCase));
            if (explicitPlan is not null)
            {
                return explicitPlan;
            }
        }

        PowerPlan? bestPlan = null;
        var bestScore = 0;

        foreach (var plan in plans)
        {
            var score = ScorePerformancePlan(plan);
            if (score > bestScore)
            {
                bestScore = score;
                bestPlan = plan;
            }
        }

        return bestPlan;
    }

    public OperationResult<PowerPlan> ActivateBoostPlan(string? preferredGuid = null, string? previousActiveGuid = null)
    {
        var plans = ListPlans();
        var selected = SelectPerformancePlan(plans, preferredGuid);
        if (selected is null)
        {
            return new OperationResult<PowerPlan>(
                false,
                "No se encontró un plan de energía de rendimiento en el equipo; se mantendrá el plan actual.");
        }

        if (!string.IsNullOrWhiteSpace(previousActiveGuid) &&
            string.Equals(selected.Guid, previousActiveGuid, StringComparison.OrdinalIgnoreCase))
        {
            return new OperationResult<PowerPlan>(
                true,
                $"El plan '{selected.Name}' ya estaba activo.",
                selected);
        }

        if (!_runner.SetActiveScheme(selected.Guid, out var error))
        {
            return new OperationResult<PowerPlan>(
                false,
                $"No se pudo activar el plan '{selected.Name}': {error ?? "error desconocido"}.");
        }

        return new OperationResult<PowerPlan>(
            true,
            $"Plan de energía activado: {selected.Name}.",
            selected);
    }

    public OperationResult<string> RestorePlan(string? originalGuid)
    {
        if (string.IsNullOrWhiteSpace(originalGuid))
        {
            return new OperationResult<string>(true, "No había un cambio de plan previo que restaurar.");
        }

        if (!_runner.SetActiveScheme(originalGuid, out var error))
        {
            return new OperationResult<string>(
                false,
                $"No se pudo restaurar el plan de energía original ({originalGuid}): {error ?? "error desconocido"}.");
        }

        return new OperationResult<string>(true, "Plan de energía original restaurado.", originalGuid);
    }

    public static IReadOnlyList<PowerPlan> ParsePlans(string rawOutput)
    {
        if (string.IsNullOrWhiteSpace(rawOutput))
        {
            return Array.Empty<PowerPlan>();
        }

        var plans = new List<PowerPlan>();
        foreach (Match match in PlanLineRegex().Matches(rawOutput))
        {
            var guid = match.Groups[1].Value.ToLowerInvariant();
            var name = match.Groups[2].Value.Trim();
            var isActive = match.Groups[3].Success;
            plans.Add(new PowerPlan(guid, name, isActive));
        }

        return plans;
    }

    private static int ScorePerformancePlan(PowerPlan plan)
    {
        if (string.Equals(plan.Guid, UltimatePerformanceGuid, StringComparison.OrdinalIgnoreCase))
        {
            return 100;
        }

        if (string.Equals(plan.Guid, ClassicHighPerformanceGuid, StringComparison.OrdinalIgnoreCase))
        {
            return 90;
        }

        var lowerName = plan.Name.ToLowerInvariant();
        if (ExcludedKeywords.Any(excluded => lowerName.Contains(excluded, StringComparison.Ordinal)))
        {
            return 0;
        }

        foreach (var (keyword, score) in PerformanceKeywords)
        {
            if (lowerName.Contains(keyword, StringComparison.Ordinal))
            {
                return score;
            }
        }

        return 0;
    }

    [GeneratedRegex(@"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s*\(([^)]+)\)\s*(\*)?")]
    private static partial Regex PlanLineRegex();

    [GeneratedRegex(@"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})")]
    private static partial Regex GuidRegex();
}
