namespace CbrCreditHistoryApp.Models;

/// <summary>
/// Версия «Технических требований к формированию показателей кредитной информации» (ТТ).
/// Данные — по официальному каталогу ЦБ: https://www.cbr.ru/ckki/poryadok-formirovaniya-kreditnoy-istorii/
/// </summary>
public sealed record TtVersion
{
    public required string Number { get; init; }        // 5.1
    public required string Validity { get; init; }      // период действия
    public required string PdfUrl { get; init; }
    public required string XsdUrl { get; init; }
    public string? Note { get; init; }                  // примечание (ред. какого акта)
    public bool IsCurrent { get; init; }
}

/// <summary>Схема из архива XSD текущей версии ТТ.</summary>
public sealed record XsdFile
{
    public required string Name { get; init; }          // Main.xsd
    public required string Role { get; init; }          // назначение
    public int ElementCount { get; init; }              // кол-во xs:element
    public int TypeCount { get; init; }                 // кол-во xs:complexType / xs:simpleType
    public int AnnotationCount { get; init; }           // кол-во xs:annotation
    public List<string> TopTypes { get; init; } = [];   // имена типов (первые)
}
