using System.Text.Json;
using CbrCreditHistoryApp.Models;

namespace CbrCreditHistoryApp.Services;

/// <summary>
/// Хранилище обращений (заявок ФЛ/ЮЛ с поручителями) — JSON-файл
/// data/applications.json рядом с приложением. Singleton.
/// </summary>
public class ApplicationStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _filePath;
    private readonly object _sync = new();

    public ApplicationStore(IWebHostEnvironment env)
    {
        var dir = Path.Combine(env.ContentRootPath, "data");
        _filePath = Path.Combine(dir, "applications.json");
        if (!File.Exists(_filePath))
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(_filePath, "[]\n");
        }
    }

    public IReadOnlyList<CreditApplication> GetList()
    {
        lock (_sync)
        {
            var list = LoadCore();
            return list.OrderByDescending(a => a.Date).ThenByDescending(a => a.CreatedAt).ToList();
        }
    }

    public CreditApplication? GetById(Guid id)
    {
        lock (_sync)
        {
            return LoadCore().FirstOrDefault(a => a.Id == id);
        }
    }

    /// <summary>Добавить новое обращение. Возвращает сохранённую запись (с Id).</summary>
    public CreditApplication Save(CreditApplication app)
    {
        lock (_sync)
        {
            var list = LoadCore();
            app.CreatedAt = DateTime.Now;
            app.ModifiedAt = null;
            list.Add(app);
            SaveCore(list);
            return app;
        }
    }

    public bool Delete(Guid id)
    {
        lock (_sync)
        {
            var list = LoadCore();
            var removed = list.RemoveAll(a => a.Id == id) > 0;
            if (removed) SaveCore(list);
            return removed;
        }
    }

    private List<CreditApplication> LoadCore()
    {
        if (!File.Exists(_filePath)) return [];
        var json = File.ReadAllText(_filePath);
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<CreditApplication>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private void SaveCore(List<CreditApplication> list)
    {
        File.WriteAllText(_filePath, JsonSerializer.Serialize(list, JsonOptions));
    }
}
