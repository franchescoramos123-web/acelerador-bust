using System.Diagnostics;
using AceleradorBust.Core;

namespace AceleradorBust.Tests;

public sealed class BoostSessionControllerTests
{
    private const string BalancedGuid = "85d583c5-cf2e-4197-80fd-3789a227a72c";
    private const string PerformanceGuid = "52521609-efc9-4268-b9ba-67dea73f18b2";

    private static (BoostSessionController Controller, FakePowerCfgRunner Power, FakeProcessGateway Process, GameEntry Game)
        CreateSut(string exePath = @"C:\Juegos\Ejemplo\juego.exe")
    {
        var fs = new FakeFileSystem();
        fs.AddFile(exePath);
        var catalog = new GameCatalog(fs, @"C:\AppData\juegos.json");
        var game = catalog.AddGame(exePath, "Juego Demo").Value!;

        var powerRunner = new FakePowerCfgRunner
        {
            ActiveGuid = BalancedGuid,
            ListOutput = $"""
                GUID de plan de energía: {BalancedGuid}  (Legion Balance Mode) *
                GUID de plan de energía: {PerformanceGuid}  (Legion Performance Mode)
                """
        };
        var powerManager = new PowerPlanManager(powerRunner);
        var processGateway = new FakeProcessGateway();
        var controller = new BoostSessionController(catalog, powerManager, processGateway);
        return (controller, powerRunner, processGateway, game);
    }

    [Fact]
    public async Task UsoNormal2_ActivarBoostYCerrarJuego_RestauraPlanOriginal()
    {
        var (controller, power, process, game) = CreateSut();
        var finishedSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        controller.SessionChanged += (_, status) =>
        {
            if (status.State == BoostState.Finished)
            {
                finishedSignal.TrySetResult();
            }
        };

        var start = await controller.StartBoostAsync(game);

        Assert.True(start.Success);
        Assert.Equal(BoostState.Active, controller.CurrentStatus.State);
        Assert.Equal(PerformanceGuid, power.ActiveGuid);
        Assert.Contains((1000, ProcessPriorityClass.High), process.PriorityHistory);

        process.SimulateProcessExit(1000);
        await finishedSignal.Task.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(BoostState.Finished, controller.CurrentStatus.State);
        Assert.Equal(BalancedGuid, power.ActiveGuid);
    }

    [Fact]
    public async Task UsoNormal3_DetenerBoostManualmente_RestauraPlanYPrioridadNormal()
    {
        var (controller, power, process, game) = CreateSut();

        await controller.StartBoostAsync(game);
        var stop = await controller.StopBoostAsync();

        Assert.True(stop.Success);
        Assert.Equal(BoostState.Idle, controller.CurrentStatus.State);
        Assert.Equal(BalancedGuid, power.ActiveGuid);
        Assert.Contains((1000, ProcessPriorityClass.Normal), process.PriorityHistory);
    }

    [Fact]
    public async Task Limite1_NoPermiteDosBoostsSimultaneos()
    {
        var (controller, _, _, game) = CreateSut();

        var first = await controller.StartBoostAsync(game);
        var second = await controller.StartBoostAsync(game);

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.Equal(BoostState.Active, controller.CurrentStatus.State);

        await controller.StopBoostAsync();
    }

    [Fact]
    public async Task ReglaR2_RealTimeSiempreSeLimitaAHigh()
    {
        var (controller, _, process, game) = CreateSut();

        var start = await controller.StartBoostAsync(game, ProcessPriorityClass.RealTime);

        Assert.True(start.Success);
        Assert.Equal(ProcessPriorityClass.High, controller.CurrentStatus.AppliedPriority);
        Assert.DoesNotContain(process.PriorityHistory, p => p.Priority == ProcessPriorityClass.RealTime);

        await controller.StopBoostAsync();
    }

    [Fact]
    public async Task Limite2_EquipoSinPlanDeRendimiento_AplicaPrioridadConAdvertencia()
    {
        var (controller, power, process, game) = CreateSut();
        power.ListOutput = $"GUID de plan de energía: {BalancedGuid}  (Equilibrado) *";

        var start = await controller.StartBoostAsync(game);

        Assert.True(start.Success);
        Assert.Equal(BoostState.Active, controller.CurrentStatus.State);
        Assert.Equal(ProcessPriorityClass.High, controller.CurrentStatus.AppliedPriority);
        Assert.Single(controller.CurrentStatus.Warnings);
        Assert.Equal(BalancedGuid, power.ActiveGuid);
        Assert.Single(process.PriorityHistory);

        await controller.StopBoostAsync();
    }

    [Fact]
    public async Task Limite3_ProcesoProtegidoAccesoDenegado_NoFallaYRestauraPlan()
    {
        var (controller, power, process, game) = CreateSut();
        process.DenyPriorityChange = true;

        var start = await controller.StartBoostAsync(game);

        Assert.True(start.Success);
        Assert.Equal(BoostState.PermissionWarning, controller.CurrentStatus.State);
        Assert.Null(controller.CurrentStatus.AppliedPriority);
        Assert.Single(controller.CurrentStatus.Warnings);
        Assert.Equal(PerformanceGuid, power.ActiveGuid);

        var stop = await controller.StopBoostAsync();
        Assert.True(stop.Success);
        Assert.Equal(BalancedGuid, power.ActiveGuid);
    }

    [Fact]
    public async Task JuegoYaAbierto_SeAdjuntaSinRelanzarNuevoProceso()
    {
        var (controller, _, process, game) = CreateSut();
        process.RegisterExistingProcess(4242);

        var start = await controller.StartBoostAsync(game);

        Assert.True(start.Success);
        Assert.Equal(0, process.StartCallCount);
        Assert.Equal(4242, controller.CurrentStatus.ProcessId);
        Assert.Contains((4242, ProcessPriorityClass.High), process.PriorityHistory);

        await controller.StopBoostAsync();
    }
}
