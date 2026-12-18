using System.Text.Json;
using AceleradorBust.Core;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AceleradorBust.App;

/// <summary>
/// Ventana principal de Acelerador Bust que hospeda la interfaz HTML/CSS/JS en WebView2.
/// </summary>
public sealed class MainForm : Form
{
    private const string VirtualHostName = "app.aceleradorbust.local";
    private const string WebView2DownloadUrl = "https://developer.microsoft.com/microsoft-edge/webview2/";

    private readonly WebView2 _webView;
    private readonly GameCatalog _catalog;
    private readonly PowerPlanManager _powerPlanManager;
    private readonly BoostSessionController _controller;

    public MainForm()
    {
        Text = "Acelerador Bust";
        MinimumSize = new Size(860, 580);
        Size = new Size(1020, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(14, 17, 23);
        TryAssignWindowIcon();

        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AceleradorBust");
        var catalogPath = Path.Combine(appDataDir, "juegos.json");

        _catalog = new GameCatalog(new LocalFileSystem(), catalogPath);
        _catalog.Load();

        _powerPlanManager = new PowerPlanManager(new WindowsPowerCfgRunner());
        _controller = new BoostSessionController(_catalog, _powerPlanManager, new WindowsProcessGateway());
        _controller.SessionChanged += OnSessionChanged;

        _webView = new WebView2
        {
            Dock = DockStyle.Fill,
            DefaultBackgroundColor = Color.FromArgb(14, 17, 23)
        };
        Controls.Add(_webView);

        Load += async (_, _) => await InitializeWebViewAsync();
        FormClosing += OnFormClosing;
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            _ = CoreWebView2Environment.GetAvailableBrowserVersionString();
            var userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AceleradorBust",
                "WebView2");
            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: userDataFolder);
            await _webView.EnsureCoreWebView2Async(environment);

            var uiFolder = Path.Combine(AppContext.BaseDirectory, "ui");
            _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
            _webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                VirtualHostName,
                uiFolder,
                CoreWebView2HostResourceAccessKind.Allow);

            _webView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
            _webView.CoreWebView2.Navigate($"https://{VirtualHostName}/index.html");
        }
        catch (WebView2RuntimeNotFoundException)
        {
            MessageBox.Show(
            $"No se encontró Microsoft Edge WebView2 Runtime, necesario para mostrar la interfaz de Acelerador Bust.\n\n" +
            $"Instala el Evergreen Runtime desde:\n{WebView2DownloadUrl}\n\n" +
            "Después, vuelve a abrir la aplicación.",
            "Falta WebView2 Runtime",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"No se pudo iniciar la interfaz WebView2: {ex.Message}",
                "Acelerador Bust",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        WebRequestMessage? request = null;
        try
        {
            request = JsonSerializer.Deserialize<WebRequestMessage>(e.WebMessageAsJson, BridgeJson.Options);
            if (request is null)
            {
                return;
            }

            var response = await HandleRequestAsync(request);
            PostToWeb(response);
        }
        catch (Exception ex)
        {
            PostToWeb(new WebResponseMessage(
                "response",
                request?.RequestId,
                false,
                $"Error inesperado en el host nativo: {ex.Message}",
                null));
        }
    }

    private async Task<WebResponseMessage> HandleRequestAsync(WebRequestMessage request)
    {
        switch (request.Action)
        {
            case "init":
            case "refresh_state":
                return new WebResponseMessage("response", request.RequestId, true, "Estado cargado.", BuildSnapshot());

            case "browse_exe":
                var picked = BrowseExecutablePath();
                return new WebResponseMessage("response", request.RequestId, true, "Selección completada.", picked);

            case "add_game":
            {
                var path = GetOptionalString(request.Payload, "path");
                var name = GetOptionalString(request.Payload, "name");
                var planGuid = GetOptionalString(request.Payload, "preferredPowerPlanGuid");
                var result = _catalog.AddGame(path, name, planGuid);
                return new WebResponseMessage("response", request.RequestId, result.Success, result.Message, BuildSnapshot());
            }

            case "remove_game":
            {
                var id = GetOptionalString(request.Payload, "id") ?? string.Empty;
                var removed = _catalog.RemoveGame(id);
                var message = removed ? "Juego eliminado de la lista." : "No se encontró el juego.";
                return new WebResponseMessage("response", request.RequestId, removed, message, BuildSnapshot());
            }

            case "update_game_plan":
            {
                var id = GetOptionalString(request.Payload, "id") ?? string.Empty;
                var planGuid = GetOptionalString(request.Payload, "preferredPowerPlanGuid");
                var result = _catalog.UpdatePreferredPowerPlan(id, planGuid);
                return new WebResponseMessage("response", request.RequestId, result.Success, result.Message, BuildSnapshot());
            }

            case "start_boost":
            {
                var gameId = GetOptionalString(request.Payload, "gameId");
                var game = _catalog.GetAll().FirstOrDefault(g =>
                    string.Equals(g.Id, gameId, StringComparison.OrdinalIgnoreCase));
                if (game is null)
                {
                    return new WebResponseMessage("response", request.RequestId, false, "Selecciona un juego válido de la lista.", BuildSnapshot());
                }

                var result = await _controller.StartBoostAsync(game);
                return new WebResponseMessage("response", request.RequestId, result.Success, result.Message, BuildSnapshot());
            }

            case "stop_boost":
            {
                var result = await _controller.StopBoostAsync();
                return new WebResponseMessage("response", request.RequestId, result.Success, result.Message, BuildSnapshot());
            }

            default:
                return new WebResponseMessage("response", request.RequestId, false, $"Acción no reconocida: {request.Action}", null);
        }
    }

    private object BrowseExecutablePath()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Selecciona el ejecutable (.exe) del juego",
            Filter = "Ejecutables de Windows (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return new { cancelled = true };
        }

        return new
        {
            cancelled = false,
            path = dialog.FileName,
            suggestedName = Path.GetFileNameWithoutExtension(dialog.FileName)
        };
    }

    private AppStateSnapshot BuildSnapshot()
    {
        var plans = _powerPlanManager.ListPlans();
        var activeGuid = _powerPlanManager.GetActivePlanGuid();
        var recommended = _powerPlanManager.SelectPerformancePlan(plans)?.Guid;

        return new AppStateSnapshot(
            _catalog.GetAll(),
            plans,
            activeGuid,
            recommended,
            BoostSessionDto.FromCore(_controller.CurrentStatus));
    }

    private void OnSessionChanged(object? sender, BoostSessionStatus status)
    {
        if (IsDisposed)
        {
            return;
        }

        BeginInvoke(() =>
        {
            if (_webView.CoreWebView2 is null || IsDisposed)
            {
                return;
            }

            PostToWeb(new WebResponseMessage(
                "session_changed",
                null,
                true,
                "Estado de sesión actualizado.",
                BuildSnapshot()));
        });
    }

    private void PostToWeb(WebResponseMessage message)
    {
        if (_webView.CoreWebView2 is null)
        {
            return;
        }

        var json = JsonSerializer.Serialize(message, BridgeJson.Options);
        _webView.CoreWebView2.PostWebMessageAsJson(json);
    }

    private static string? GetOptionalString(JsonElement? element, string propertyName)
    {
        if (element is null || element.Value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return element.Value.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private void TryAssignWindowIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "app.ico");
            if (File.Exists(iconPath))
            {
                Icon = new Icon(iconPath);
                return;
            }

            if (File.Exists(Application.ExecutablePath))
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
        }
        catch
        {
            // Conserva el ícono predeterminado si no hay un .ico disponible.
        }
    }

    private void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        _controller.SessionChanged -= OnSessionChanged;
        _controller.Dispose();
    }
}
