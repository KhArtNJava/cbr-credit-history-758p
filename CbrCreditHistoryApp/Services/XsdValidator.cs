using System.Xml;
using System.Xml.Schema;

namespace CbrCreditHistoryApp.Services;

/// <summary>
/// Валидация XML-документа по XSD-схемам ТТ 5.1 (каталог tt_5_1).
/// Внимание: в .NET 10 XmlSchemaSet.Add(...) НЕ подтягивает xs:include автоматически
/// (проверено тестами), поэтому в набор добавляются ВСЕ *.xsd каталога схем
/// (Main.xsd + BKIApiCommonTypes + ReferencesTypes + Blocks + Events + BlocksCur +
/// NotificationOfAcceptance + NotificationOfReceipt). Дубликаты типов отсутствуют.
/// </summary>
public class XsdValidator
{
    private readonly XmlSchemaSet _set;
    private readonly bool _ready;
    private readonly string? _loadError;

    public XsdValidator(XsdCatalogService catalog)
    {
        var dir = catalog.XsdDirectory;
        if (!Directory.Exists(dir))
        {
            _ready = false;
            _loadError = $"Каталог схем не найден: {dir}";
            _set = new XmlSchemaSet();
            return;
        }

        var files = Directory.EnumerateFiles(dir, "*.xsd").ToList();
        if (files.Count == 0)
        {
            _ready = false;
            _loadError = $"В каталоге схем нет XSD-файлов: {dir}";
            _set = new XmlSchemaSet();
            return;
        }

        var set = new XmlSchemaSet();
        try
        {
            foreach (var f in files)
            {
                set.Add(null, f);
            }
            _set = set;
            _ready = true;
        }
        catch (Exception ex) // XmlException и др. — любая ошибка загрузки схем
        {
            _ready = false;
            _loadError = $"Не удалось загрузить XSD-схемы: {ex.Message}";
            _set = new XmlSchemaSet();
        }
    }

    /// <summary>Схемы загружены и готовы к валидации.</summary>
    public bool IsReady => _ready;

    /// <summary>Причина, если схемы не готовы (для отчёта в интерфейсе).</summary>
    public string? LoadError => _loadError;

    /// <summary>
    /// Валидирует XML-строку по схеме ТТ 5.1.
    /// Возвращает (valid, список ошибок); пустой список при успехе.
    /// </summary>
    public (bool Valid, List<string> Errors) Validate(string xml)
    {
        var errors = new List<string>();
        if (!_ready)
        {
            return (false, [LoadError ?? "XSD-схемы недоступны"]);
        }

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersFromEntities = 0,
            ValidationType = ValidationType.Schema,
            ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints,
            Schemas = _set,
        };

        bool valid = true;
        settings.ValidationEventHandler += (sender, e) =>
        {
            valid = false;
            var line = e.Exception?.LineNumber > 0 ? $" (строка {e.Exception.LineNumber})" : string.Empty;
            errors.Add($"[{(e.Severity == XmlSeverityType.Error ? "ERROR" : "WARNING")}{line}] {e.Message}");
        };

        using var stringReader = new StringReader(xml);
        using var reader = XmlReader.Create(stringReader, settings);
        try
        {
            while (reader.Read())
            {
                // только прогон валидации
            }
        }
        catch (XmlException ex)
        {
            valid = false;
            errors.Add($"Ошибка разбора XML: {ex.Message}");
        }

        return (valid, errors);
    }
}
