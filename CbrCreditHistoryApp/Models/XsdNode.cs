namespace CbrCreditHistoryApp.Models;

/// <summary>Узел дерева XSD-схемы (тип, элемент, атрибут, значение перечисления).</summary>
public sealed record XsdNode
{
    public required string Name { get; init; }
    public required string Kind { get; init; }      // complexType | simpleType | element | attribute | enum | schema
    public string? Base { get; init; }              // базовый тип (extends/restriction) или xs:type
    public string? MinOccurs { get; init; }
    public string? MaxOccurs { get; init; }
    public string? Annotation { get; init; }        // xs:annotation/xs:documentation
    public List<XsdNode> Children { get; init; } = [];

    /// <summary>Полное количество узлов в поддереве (включая текущий).</summary>
    public int CountAll() => 1 + Children.Sum(c => c.CountAll());
}
