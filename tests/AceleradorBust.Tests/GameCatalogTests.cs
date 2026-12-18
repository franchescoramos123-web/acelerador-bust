using AceleradorBust.Core;

namespace AceleradorBust.Tests;

public sealed class GameCatalogTests
{
    private const string CatalogPath = @"C:\AppData\juegos.json";

    [Fact]
    public void UsoNormal1_AgregarJuegoValido_PersisteAlRecargar()
    {
        var fs = new FakeFileSystem();
        var exePath = @"C:\Juegos\Ejemplo\juego.exe";
        fs.AddFile(exePath);

        var catalog = new GameCatalog(fs, CatalogPath);
        var addResult = catalog.AddGame(exePath, "Mi Juego");

        Assert.True(addResult.Success);
        Assert.NotNull(addResult.Value);
        Assert.Equal("Mi Juego", addResult.Value!.Name);

        var reloaded = new GameCatalog(fs, CatalogPath);
        var items = reloaded.Load();
        Assert.Single(items);
        Assert.Equal(Path.GetFullPath(exePath), items[0].ExecutablePath);
    }

    [Fact]
    public void EntradaInvalida1_RutaInexistente_EsRechazada()
    {
        var fs = new FakeFileSystem();
        var catalog = new GameCatalog(fs, CatalogPath);

        var result = catalog.AddGame(@"C:\NoExiste\juego.exe");

        Assert.False(result.Success);
        Assert.Empty(catalog.GetAll());
    }

    [Fact]
    public void EntradaInvalida2_ArchivoNoExe_EsRechazado()
    {
        var fs = new FakeFileSystem();
        var txtPath = @"C:\Docs\notas.txt";
        fs.AddFile(txtPath);

        var catalog = new GameCatalog(fs, CatalogPath);
        var result = catalog.AddGame(txtPath);

        Assert.False(result.Success);
        Assert.Contains(".exe", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(catalog.GetAll());
    }

    [Fact]
    public void EntradaInvalida3_JuegoDuplicado_EsRechazado()
    {
        var fs = new FakeFileSystem();
        var exePath = @"C:\Juegos\Ejemplo\juego.exe";
        fs.AddFile(exePath);

        var catalog = new GameCatalog(fs, CatalogPath);
        Assert.True(catalog.AddGame(exePath).Success);

        var duplicate = catalog.AddGame(@"c:\juegos\ejemplo\JUEGO.EXE");

        Assert.False(duplicate.Success);
        Assert.Single(catalog.GetAll());
    }
}
