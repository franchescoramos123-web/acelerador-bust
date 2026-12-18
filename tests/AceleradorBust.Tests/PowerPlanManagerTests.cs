using AceleradorBust.Core;

namespace AceleradorBust.Tests;

public sealed class PowerPlanManagerTests
{
    private const string SpanishLegionOutput = """
        Combinaciones de energía existentes (* activas)
        ------------------------------------------------
        GUID de plan de energía: 16edbccd-dee9-4ec4-ace5-2f0b5f2a8975  (Legion Quiet Mode)
        GUID de plan de energía: 381b4222-f694-41f0-9685-ff5bb260df2e  (Equilibrado)
        GUID de plan de energía: 52521609-efc9-4268-b9ba-67dea73f18b2  (Legion Performance Mode)
        GUID de plan de energía: 85d583c5-cf2e-4197-80fd-3789a227a72c  (Legion Balance Mode ) *
        """;

    [Fact]
    public void ParsePlans_DetectaPlanesYActivoEnSalidaRealEspanol()
    {
        var plans = PowerPlanManager.ParsePlans(SpanishLegionOutput);

        Assert.Equal(4, plans.Count);
        Assert.Equal("Legion Balance Mode", plans[3].Name);
        Assert.True(plans[3].IsActive);
        Assert.Equal("52521609-efc9-4268-b9ba-67dea73f18b2", plans[2].Guid);
    }

    [Fact]
    public void SelectPerformancePlan_EligeLegionPerformanceModeAutomaticamente()
    {
        var runner = new FakePowerCfgRunner
        {
            ListOutput = SpanishLegionOutput,
            ActiveGuid = "85d583c5-cf2e-4197-80fd-3789a227a72c"
        };
        var manager = new PowerPlanManager(runner);

        var selected = manager.SelectPerformancePlan(manager.ListPlans());

        Assert.NotNull(selected);
        Assert.Equal("52521609-efc9-4268-b9ba-67dea73f18b2", selected!.Guid);
    }

    [Fact]
    public void GetActivePlanGuid_DevuelveGuidActivoNormalizado()
    {
        var runner = new FakePowerCfgRunner
        {
            ActiveGuid = "85D583C5-CF2E-4197-80FD-3789A227A72C"
        };
        var manager = new PowerPlanManager(runner);

        var activeGuid = manager.GetActivePlanGuid();

        Assert.Equal("85d583c5-cf2e-4197-80fd-3789a227a72c", activeGuid);
    }

    [Fact]
    public void GetActivePlanGuid_SinGuidEnConsulta_UsaPlanMarcadoComoActivo()
    {
        var runner = new FakePowerCfgRunner
        {
            ListOutput = "GUID de plan de energía: 85d583c5-cf2e-4197-80fd-3789a227a72c  (Equilibrado) *"
        };
        var manager = new PowerPlanManager(runner);

        var activeGuid = manager.GetActivePlanGuid();

        Assert.Equal("85d583c5-cf2e-4197-80fd-3789a227a72c", activeGuid);
    }

    [Fact]
    public void Limite2_SinPlanDeRendimiento_RetornaFalloControlado()
    {
        var runner = new FakePowerCfgRunner
        {
            ListOutput = """
                Power Scheme GUID: 381b4222-f694-41f0-9685-ff5bb260df2e  (Balanced) *
                Power Scheme GUID: a1841308-3541-4fab-bc81-f71556f20b4a  (Power saver)
                """,
            ActiveGuid = "381b4222-f694-41f0-9685-ff5bb260df2e"
        };
        var manager = new PowerPlanManager(runner);

        var result = manager.ActivateBoostPlan(previousActiveGuid: runner.ActiveGuid);

        Assert.False(result.Success);
        Assert.Empty(runner.ActivatedGuids);
    }
}
