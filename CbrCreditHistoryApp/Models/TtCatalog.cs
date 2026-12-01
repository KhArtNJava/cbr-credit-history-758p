namespace CbrCreditHistoryApp.Models;

public static class TtCatalog
{
    public static readonly IReadOnlyList<TtVersion> Versions =
    [
        new()
        {
            Number = "5.1",
            Validity = "с 01.07.2026",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/185177/tech_5_1_19112025.pdf",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/185178/tech_5_1_19112025.zip",
            Note = "ред. 7186-У",
            IsCurrent = true
        },
        new()
        {
            Number = "5.0",
            Validity = "с 01.04.2026",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/185175/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/185176/"
        },
        new()
        {
            Number = "4.1",
            Validity = "01.10.2025 – 30.06.2026",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/176885/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/176886/",
            Note = "ред. 6878-У"
        },
        new()
        {
            Number = "4.0",
            Validity = "тестовая",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/172340/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/172341/"
        },
        new()
        {
            Number = "3.0",
            Validity = "01.03.2025 – 30.09.2025",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/170444/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/170445/"
        },
        new()
        {
            Number = "2.2",
            Validity = "01.10.2024 – 30.09.2025",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/162425/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/162426/"
        },
        new()
        {
            Number = "2.1",
            Validity = "тестовая",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/160496/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/160497/"
        },
        new()
        {
            Number = "2.0",
            Validity = "тестовая",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/156391/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/156393/",
            Note = "есть и JSON-формат: 156392"
        },
        new()
        {
            Number = "1.2",
            Validity = "01.10.2023 – 30.09.2024",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/156576/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/156577/"
        },
        new()
        {
            Number = "1.1",
            Validity = "—",
            PdfUrl = "https://www.cbr.ru/Content/Document/File/150239/",
            XsdUrl = "https://www.cbr.ru/Content/Document/File/150240/"
        },
        new()
        {
            Number = "1.0",
            Validity = "—",
            PdfUrl = "https://www.cbr.ru/Crosscut/LawActs/File/6164",
            XsdUrl = "—"
        }
    ];
}
