using System.Text.Json;

namespace AceleradorBust.Core;

/// <summary>
/// Administra la lista persistente de juegos validando ejecutables (.exe) y evitando duplicados (R4).
/// </summary>
public sealed class GameCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly IFileSystem _fileSystem;
    private readonly string _catalogFilePath;
    private readonly List<GameEntry> _games = [];

    public GameCatalog(IFileSystem fileSystem, string catalogFilePath)
    {
        _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        _catalogFilePath = string.IsNullOrWhiteSpace(catalogFilePath)
            ? throw new ArgumentException("La ruta del catálogo no puede estar vacía.", nameof(catalogFilePath))
            : catalogFilePath;
    }

    public IReadOnlyList<GameEntry> Load()
    {
        _games.Clear();
        if (!_fileSystem.FileExists(_catalogFilePath))
        {
            return _games.AsReadOnly();
        }

        var json = _fileSystem.ReadAllText(_catalogFilePath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return _games.AsReadOnly();
        }

        var loaded = JsonSerializer.Deserialize<List<GameEntry>>(json, JsonOptions);
        if (loaded is not null)
        {
            _games.AddRange(loaded);
        }

        return _games.AsReadOnly();
    }

    public IReadOnlyList<GameEntry> GetAll() => _games.AsReadOnly();

    public OperationResult<GameEntry> ValidateExecutablePath(string? rawPath)
    {
        if (string.IsNullOrWhiteSpace(rawPath))
        {
            return new OperationResult<GameEntry>(false, "La ruta del ejecutable no puede estar vacía.");
        }

        string normalizedPath;
        try
        {
            normalizedPath = Path.GetFullPath(rawPath.Trim().Trim('"'));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return new OperationResult<GameEntry>(false, $"La ruta '{rawPath}' no es válida.");
        }

        if (!string.Equals(Path.GetExtension(normalizedPath), ".exe", StringComparison.OrdinalIgnoreCase))
        {
            return new OperationResult<GameEntry>(false, "Solo se admiten archivos ejecutables con extensión .exe.");
        }

        if (!_fileSystem.FileExists(normalizedPath))
        {
            return new OperationResult<GameEntry>(false, $"No se encontró el ejecutable en: {normalizedPath}");
        }

        return new OperationResult<GameEntry>(
            true,
            "Ejecutable válido.",
            new GameEntry(Guid.NewGuid().ToString("N"), Path.GetFileNameWithoutExtension(normalizedPath), normalizedPath));
    }

    public OperationResult<GameEntry> AddGame(string? rawPath, string? customName = null, string? preferredPowerPlanGuid = null)
    {
        var validation = ValidateExecutablePath(rawPath);
        if (!validation.Success || validation.Value is null)
        {
            return validation;
        }

        var normalizedPath = validation.Value.ExecutablePath;
        if (_games.Any(g => string.Equals(g.ExecutablePath, normalizedPath, StringComparison.OrdinalIgnoreCase)))
        {
            return new OperationResult<GameEntry>(false, "El juego ya existe en la lista.");
        }

        var displayName = string.IsNullOrWhiteSpace(customName)
            ? validation.Value.Name
            : customName.Trim();

        var entry = new GameEntry(
            Guid.NewGuid().ToString("N"),
            displayName,
            normalizedPath,
            string.IsNullOrWhiteSpace(preferredPowerPlanGuid) ? null : preferredPowerPlanGuid.Trim());

        _games.Add(entry);
        Save();
        return new OperationResult<GameEntry>(true, $"Juego '{entry.Name}' agregado correctamente.", entry);
    }

    public bool RemoveGame(string id)
    {
        var removed = _games.RemoveAll(g => string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase)) > 0;
        if (removed)
        {
            Save();
        }
        return removed;
    }

    public OperationResult<GameEntry> UpdatePreferredPowerPlan(string id, string? powerPlanGuid)
    {
        var index = _games.FindIndex(g => string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return new OperationResult<GameEntry>(false, "No se encontró el juego en la lista.");
        }

        var updated = _games[index] with
        {
            PreferredPowerPlanGuid = string.IsNullOrWhiteSpace(powerPlanGuid) ? null : powerPlanGuid.Trim()
        };

        _games[index] = updated;
        Save();
        return new OperationResult<GameEntry>(true, "Plan preferido actualizado.", updated);
    }

    private void Save()
    {
        var json = JsonSerializer.Serialize(_games, JsonOptions);
        _fileSystem.WriteAllText(_catalogFilePath, json);
    }
}
