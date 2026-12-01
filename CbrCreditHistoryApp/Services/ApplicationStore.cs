using System.Globalization;
using System.Text.Json;
using CbrCreditHistoryApp.Models;

namespace CbrCreditHistoryApp.Services;

/// <summary>
/// Хранилище обращений (схема ТТ 5.1) — JSON-файл data/applications.json рядом с приложением.
/// При чтении автоматически мигрирует записи старой схемы (ключ "BankName") в новую модель.
/// Singleton.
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
            var (list, migrated) = LoadCore();
            if (migrated) SaveCore(list); // фиксируем новый формат на диске
            return list
                .OrderByDescending(a => a.ApplicationDate)
                .ThenByDescending(a => a.CreatedAt)
                .ToList();
        }
    }

    public CreditApplication? GetById(Guid id)
    {
        lock (_sync)
        {
            var (list, migrated) = LoadCore();
            if (migrated) SaveCore(list);
            return list.FirstOrDefault(a => a.Id == id);
        }
    }

    /// <summary>Добавить новое обращение. Возвращает сохранённую запись (с Id, УИД, regNumberDoc).</summary>
    public CreditApplication Save(CreditApplication app)
    {
        lock (_sync)
        {
            var list = LoadCore().list;
            app.CreatedAt = DateTime.Now;
            app.ModifiedAt = null;
            if (string.IsNullOrWhiteSpace(app.Uid)) app.Uid = UidGenerator.New();
            if (string.IsNullOrWhiteSpace(app.RegNumberDoc))
                app.RegNumberDoc = "APP-" + app.Id.ToString("N").ToUpperInvariant();
            list.Add(app);
            SaveCore(list);
            return app;
        }
    }

    public bool Delete(Guid id)
    {
        lock (_sync)
        {
            var (list, _) = LoadCore();
            var removed = list.RemoveAll(a => a.Id == id) > 0;
            if (removed) SaveCore(list);
            return removed;
        }
    }

    private (List<CreditApplication> list, bool migrated) LoadCore()
    {
        if (!File.Exists(_filePath)) return ([], false);
        var json = File.ReadAllText(_filePath);
        if (string.IsNullOrWhiteSpace(json)) return ([], false);
        try
        {
            using var doc = JsonDocument.Parse(json);
            var list = new List<CreditApplication>();
            var migrated = false;
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("BankName", out _))
                {
                    // Старая схема (BankName/ProductType/Amount/Applicant{Name,Passport,...}) → новая модель ТТ 5.1
                    list.Add(MigrateLegacy(item));
                    migrated = true;
                }
                else
                {
                    list.Add(item.Deserialize<CreditApplication>(JsonOptions) ?? new CreditApplication());
                }
            }
            return (list, migrated);
        }
        catch (JsonException)
        {
            return ([], false);
        }
    }

    private void SaveCore(List<CreditApplication> list)
    {
        File.WriteAllText(_filePath, JsonSerializer.Serialize(list, JsonOptions));
    }

    // ================= Миграция старой схемы =================

    private static CreditApplication MigrateLegacy(JsonElement e)
    {
        var id = e.TryGetProperty("Id", out var idEl) && Guid.TryParse(idEl.GetString(), out var g) ? g : Guid.NewGuid();
        var date = e.TryGetProperty("Date", out var dEl) && dEl.TryGetDateTime(out var dt) ? dt : DateTime.Now;
        if (date.Kind == DateTimeKind.Unspecified) date = date.ToLocalTime();
        var appDate = DateOnly.FromDateTime(date);

        var app = new CreditApplication
        {
            Id = id,
            RegNumberDoc = "APP-" + id.ToString("N").ToUpperInvariant(),
            DateTimeDoc = date,
            // Источник — блок 46 (банк)
            SourceCode = "1",
            SourceRegistered = true,
            SourceFullName = LightUpper(e.GetStringProp("BankName")) ?? string.Empty,
            SourceCreditInfoDate = appDate,
            // Обращение — блок 55/45
            ApplicationSum = e.TryGetProperty("Amount", out var am) && am.TryGetDecimal(out var dec)
                ? dec.ToString("0.00", CultureInfo.InvariantCulture)
                : null,
            ApplicationCurrency = LightUpper(e.GetStringProp("Currency")) ?? "RUB",
            Uid = UidGenerator.New(),
            ApplicationDate = appDate,
            WayCode = "-",
            PurposeCodes = [MapPurpose(e.GetStringProp("ProductType"))],
            StageCode = "1",
            StageDate = appDate,
            ApplicationCode = "6",
            PlatformExist = false,
            CreatedAt = e.TryGetProperty("CreatedAt", out var ca) && ca.TryGetDateTime(out var cadt)
                ? (cadt.Kind == DateTimeKind.Unspecified ? cadt.ToLocalTime() : cadt)
                : DateTime.Now,
            ModifiedAt = e.TryGetProperty("ModifiedAt", out var ma) && ma.ValueKind == JsonValueKind.String
                ? ma.GetDateTime()
                : (DateTime?)null,
        };

        if (e.TryGetProperty("Applicant", out var ap) && ap.ValueKind == JsonValueKind.Object)
        {
            var kind = ap.TryGetProperty("Kind", out var k) && k.GetInt32() == 1 ? SubjectKind.UL : SubjectKind.FL;
            if (kind == SubjectKind.UL)
            {
                app.ApplicantKind = SubjectKind.UL;
                app.ApplicantUl = MapOrg(ap);
            }
            else
            {
                app.ApplicantKind = SubjectKind.FL;
                app.ApplicantFl = MapPerson(ap);
            }
        }

        if (e.TryGetProperty("Guarantors", out var gs) && gs.ValueKind == JsonValueKind.Array)
        {
            foreach (var gEl in gs.EnumerateArray())
            {
                if (gEl.ValueKind != JsonValueKind.Object || !gEl.TryGetProperty("Info", out var info)) continue;
                var gKind = info.TryGetProperty("Kind", out var k) && k.GetInt32() == 1 ? SubjectKind.UL : SubjectKind.FL;
                app.Guarantors.Add(new Guarantor
                {
                    Id = gEl.TryGetProperty("Id", out var gid) && Guid.TryParse(gid.GetString(), out var gg) ? gg : Guid.NewGuid(),
                    Kind = gKind,
                    Fl = gKind == SubjectKind.FL ? MapPerson(info) : new PersonData(),
                    Ul = gKind == SubjectKind.UL ? MapOrg(info) : new OrgData(),
                    Note = gEl.TryGetProperty("Scope", out var sc) ? sc.GetString() : null,
                });
            }
        }

        return app;
    }

    private static PersonData MapPerson(JsonElement p)
    {
        var person = new PersonData();
        ApplyName(person, p.GetStringProp("Name"));
        person.BirthDate = ParseDate(p.GetStringProp("Dob"));
        var inn = p.GetStringProp("Inn");
        if (!string.IsNullOrWhiteSpace(inn))
        {
            person.HasTax = true;
            person.TaxNum = inn.Trim().ToUpperInvariant();
        }
        ApplyPassport(person, p.GetStringProp("Passport"));
        person.DocIssuer = LightUpper(p.GetStringProp("PassportIssuer"));
        person.DocIssueDate = ParseDate(p.GetStringProp("PassportDate"));
        return person;
    }

    private static OrgData MapOrg(JsonElement p)
    {
        var name = LightUpper(p.GetStringProp("Name")) ?? string.Empty;
        return new OrgData
        {
            FullName = name,
            ShortName = name,
            HasTax = !string.IsNullOrWhiteSpace(p.GetStringProp("Inn")),
            TaxNum = p.GetStringProp("Inn")?.Trim().ToUpperInvariant(),
        };
    }

    /// <summary>«Иванов Иван Иваныч» → lastName/firstName/middleName (заглавные, по Light1-требованиям).</summary>
    private static void ApplyName(PersonData p, string? name)
    {
        var parts = (name ?? string.Empty).Trim().ToUpperInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
        p.LastName = parts.Length > 0 ? parts[0] : string.Empty;
        p.FirstName = parts.Length > 1 ? parts[1] : string.Empty;
        p.MiddleName = parts.Length > 2 ? parts[2] : null;
    }

    /// <summary>«45 10 123456» → docSeries «4510» + docNum «123456».</summary>
    private static void ApplyPassport(PersonData p, string? passport)
    {
        var digits = (passport ?? string.Empty).Replace(" ", "").Replace("-", "");
        if (digits.Length >= 6)
        {
            p.DocSeries = digits[..4];
            p.DocNum = digits[4..];
        }
        else if (digits.Length > 0)
        {
            p.DocNum = digits;
        }
    }

    /// <summary>«Ипотечный кредит» → «2» (приобретение недвижимости) и т.п.; иначе «19» (цель не определена).</summary>
    private static string MapPurpose(string? product)
    {
        var s = product?.ToLowerInvariant() ?? string.Empty;
        if (s.Contains("ипотеч") || s.Contains("недвижимост")) return "2";
        if (s.Contains("автомобил") || s.Contains("авто") || s.Contains("мото")) return "21";
        if (s.Contains("оборотн")) return "1";
        if (s.Contains("рассрочк") || s.Contains("pos")) return "14";
        if (s.Contains("образован")) return "16";
        if (s.Contains("лизинг")) return "11";
        return "19";
    }

    private static DateOnly? ParseDate(string? s) =>
        s is not null &&
        DateOnly.TryParseExact(s.Trim(), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d
            : null;

    /// <summary>Приводит к виду, допустимому для *Light1-типов (без строчных, без краевых пробелов).</summary>
    private static string? LightUpper(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim().ToUpperInvariant();
}

/// <summary>Вспомогательные расширения для чтения JSON (статический класс — требование CS1106).</summary>
internal static class LegacyJson
{
    /// <summary>Возвращает строковое свойство объекта JSON или null, если его нет.</summary>
    public static string? GetStringProp(this JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String
            ? p.GetString()
            : null;
}
