using System.Xml.Linq;
using CbrCreditHistoryApp.Models;

namespace CbrCreditHistoryApp.Services;

/// <summary>
/// Парсит локальные XSD-схемы ТТ 5.1 (каталог ../../tt_5_1 относительно приложения)
/// и строит каталог с количеством элементов/типов/комментариев.
/// </summary>
public class XsdCatalogService
{
    private static readonly XNamespace Xsd = "http://www.w3.org/2001/XMLSchema";

    private static readonly Dictionary<string, string> Roles = new()
    {
        ["Main.xsd"] = "Корневой элемент <Document>: источник (46/47/48), Subject_FL / Subject_UL, Title, Events; версии в атрибутах, xs:annotation с описаниями",
        ["Blocks.xsd"] = "Блоки показателей кредитной информации (112 типов)",
        ["BlocksCur.xsd"] = "Текущие (активные) блоки",
        ["Events.xsd"] = "События FL_Event_* / UL_Event_* (суффиксы _current / _new)",
        ["ReferencesTypes.xsd"] = "Типы справочников (коды)",
        ["BKIApiCommonTypes.xsd"] = "Общие типы API БКИ",
        ["NotificationOfAcceptance.xsd"] = "Извещение о принятии / частичном принятии / непринятии",
        ["NotificationOfReceipt.xsd"] = "Уведомление о получении"
    };

    private static readonly Dictionary<string, int> Order = new()
    {
        ["Main.xsd"] = 0,
        ["Blocks.xsd"] = 1,
        ["BlocksCur.xsd"] = 2,
        ["Events.xsd"] = 3,
        ["ReferencesTypes.xsd"] = 4,
        ["BKIApiCommonTypes.xsd"] = 5,
        ["NotificationOfAcceptance.xsd"] = 6,
        ["NotificationOfReceipt.xsd"] = 7
    };

    private readonly string _xsdDirectory;

    /// <summary>Каталог со XSD-схемами ТТ 5.1 (для валидатора и других потребителей).</summary>
    public string XsdDirectory => _xsdDirectory;

    public XsdCatalogService(IHostEnvironment env)
    {
        // Ищем tt_5_1 рядом с корнем проекта приложения (каталог документации).
        var candidates = new[]
        {
            env.ContentRootPath,
            Path.Combine(env.ContentRootPath, ".."),
            Path.Combine(env.ContentRootPath, "..", "..")
        };
        _xsdDirectory = candidates
            .Select(c => Path.Combine(c, "tt_5_1"))
            .FirstOrDefault(d => d is { } d2 && Directory.Exists(d2) && Directory.EnumerateFiles(d2, "*.xsd").Any())
            ?? Path.Combine(env.ContentRootPath, "tt_5_1");
    }

    public bool HasLocalXsd => Directory.Exists(_xsdDirectory)
                               && Directory.EnumerateFiles(_xsdDirectory, "*.xsd").Any();

    public IReadOnlyList<XsdFile> BuildCatalog()
    {
        if (!HasLocalXsd) return [];

        var files = Directory.EnumerateFiles(_xsdDirectory, "*.xsd")
                             .Select(Path.GetFileName)
                             .Where(n => n is not null)
                             .Select(n => n!)
                             .ToList();
        files.Sort((a, b) =>
        {
            int ia = Order.ContainsKey(a) ? Order[a] : int.MaxValue;
            int ib = Order.ContainsKey(b) ? Order[b] : int.MaxValue;
            return ia.CompareTo(ib);
        });

        return files.Select(Parse).ToList();
    }

    private XsdFile Parse(string fileName)
    {
        var path = Path.Combine(_xsdDirectory, fileName);
        var doc = XDocument.Load(path);
        var root = doc.Root!;

        var elements = root.Descendants(Xsd + "element").ToList();
        var types = root.Descendants(Xsd + "complexType").ToList();
        var annotations = root.Descendants(Xsd + "annotation").ToList();
        var topTypes = root.Elements(Xsd + "complexType")
            .Select(t => (string?)t.Attribute("name"))
            .Where(n => n is not null)
            .Cast<string>()
            .Take(6)
            .ToList();

        return new XsdFile
        {
            Name = fileName,
            Role = Roles.TryGetValue(fileName, out var r) ? r : "—",
            ElementCount = elements.Count,
            TypeCount = types.Count,
            AnnotationCount = annotations.Count,
            TopTypes = topTypes
        };
    }

    // ---------- Дерево схемы ----------

    /// <summary>Имя файла из каталога схем (или null, если не найден).</summary>
    public string? ResolveFile(string fileName)
    {
        fileName = Path.GetFileName(fileName);
        var path = Path.Combine(_xsdDirectory, fileName);
        return File.Exists(path) ? fileName : null;
    }

    /// <summary>Строит дерево верхнеуровневых деклараций схемы (complexType/simpleType/element).</summary>
    public XsdNode? GetSchemaTree(string fileName)
    {
        var file = ResolveFile(fileName);
        if (file is null) return null;

        var root = XDocument.Load(Path.Combine(_xsdDirectory, file)).Root!;
        return new XsdNode
        {
            Name = file,
            Kind = "schema",
            Annotation = (string?)root.Attribute("targetNamespace"),
            Children = root.Elements()
                           .Where(e => e.Name.LocalName is "complexType" or "simpleType" or "element")
                           .Select(BuildNode)
                           .Where(n => n is not null)
                           .Select(n => n!)
                           .ToList()
        };
    }

    private static XsdNode? BuildNode(XElement e)
    {
        switch (e.Name.LocalName)
        {
            case "complexType":
                return new XsdNode
                {
                    Name = (string?)e.Attribute("name") ?? "(анонимный)",
                    Kind = "complexType",
                    Base = (string?)e.Element(Xsd + "extension")?.Attribute("base")
                           ?? (string?)e.Element(Xsd + "restriction")?.Attribute("base"),
                    Annotation = GetAnnotation(e),
                    Children = CollectChildren(e)
                };

            case "simpleType":
                var node = new XsdNode
                {
                    Name = (string?)e.Attribute("name") ?? "(анонимный)",
                    Kind = "simpleType",
                    Annotation = GetAnnotation(e)
                };
                foreach (var en in e.Descendants(Xsd + "enumeration"))
                {
                    node.Children.Add(new XsdNode
                    {
                        Name = (string?)en.Attribute("value") ?? "(пусто)",
                        Kind = "enum"
                    });
                }
                return node;

            case "element":
                return new XsdNode
                {
                    Name = (string?)e.Attribute("name") ?? "(анонимный)",
                    Kind = "element",
                    Base = (string?)e.Attribute("type"),
                    MinOccurs = (string?)e.Attribute("minOccurs"),
                    MaxOccurs = (string?)e.Attribute("maxOccurs"),
                    Annotation = GetAnnotation(e)
                };

            default:
                return null;
        }
    }

    /// <summary>
    /// Собирает дочерние узлы, «проходя насквозь» xs:sequence/xs:choice/xs:all/
    /// xs:extension/xs:restriction.
    /// </summary>
    private static List<XsdNode> CollectChildren(XElement e)
    {
        var result = new List<XsdNode>();
        foreach (var c in e.Elements())
        {
            switch (c.Name.LocalName)
            {
                case "element":
                    result.Add(new XsdNode
                    {
                        Name = (string?)c.Attribute("name") ?? "(анонимный)",
                        Kind = "element",
                        Base = (string?)c.Attribute("type"),
                        MinOccurs = (string?)c.Attribute("minOccurs"),
                        MaxOccurs = (string?)c.Attribute("maxOccurs"),
                        Annotation = GetAnnotation(c)
                    });
                    break;

                case "attribute":
                    result.Add(new XsdNode
                    {
                        Name = (string?)c.Attribute("name") ?? "(анонимный)",
                        Kind = "attribute",
                        Base = (string?)c.Attribute("type"),
                        Annotation = GetAnnotation(c)
                    });
                    break;

                case "complexType":
                case "simpleType":
                    var nested = BuildNode(c);
                    if (nested is not null) result.Add(nested);
                    break;

                case "sequence":
                case "choice":
                case "all":
                case "extension":
                case "restriction":
                    result.AddRange(CollectChildren(c));
                    break;
                // annotation и прочие — пропускаем (annotation уже учтён отдельно)
            }
        }
        return result;
    }

    private static string? GetAnnotation(XElement e)
    {
        var text = e.Element(Xsd + "annotation")
                    ?.Descendants(Xsd + "documentation")
                    .FirstOrDefault()?.Value;
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
