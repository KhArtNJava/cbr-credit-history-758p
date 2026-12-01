using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using CbrCreditHistoryApp.Models;

namespace CbrCreditHistoryApp.Services;

/// <summary>
/// Выгрузка обращения в XML строго по схеме ТТ 5.1 (версия 5.1):
/// корневой элемент <c>Document</c> (Main.xsd) → <c>Source</c> (блок 46 — источник) →
/// <c>Data</c> (субъекты: заявитель + поручители; у каждого события 1.1
/// <c>FL_Event_1_1</c>/<c>UL_Event_1_1</c>, operationCode="A", с блоком 55/45).
/// Одно обращение — один XML-файл. Общий УИД у всех субъектов;
/// роль: заявитель "1" (заёмщик), поручитель "2".
/// </summary>
public static class ApplicationsXmlExporter
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly XmlWriterSettings WriterSettings = new() { Indent = true, IndentChars = "  " };

    /// <summary>Формирует XML-документ ТТ 5.1 для одного обращения.</summary>
    public static string BuildXml(CreditApplication app)
    {
        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), BuildDocument(app));
        var sb = new StringBuilder();
        using (var writer = XmlWriter.Create(sb, WriterSettings))
        {
            doc.Save(writer);
        }
        return sb.ToString();
    }

    private static XElement BuildDocument(CreditApplication a)
    {
        // subjectsCount — количество субъектов в Data; groupBlocksCount — количество групп блоков (событий)
        var root = new XElement("Document",
            new XAttribute("schemaVersion", "5.1"),
            IfNotNull("inn", Light(a.SourceTaxNum)),
            IfNotNull("ogrn", Light(a.Ogrn)),
            IfNotNull("sourceID", a.SourceLei),
            new XAttribute("regNumberDoc", Light(a.RegNumberDoc) ?? a.RegNumberDoc),
            new XAttribute("dateTimeDoc", EventDateTime(a.DateTimeDoc)),
            new XAttribute("subjectsCount", a.SubjectsCount),
            new XAttribute("groupBlocksCount", a.SubjectsCount));

        root.Add(BuildSource(a));
        root.Add(BuildData(a));
        return root;
    }

    // ================= Source — блок 46 (FL_46_UL_36_OrgSource) =================

    private static XElement BuildSource(CreditApplication a)
    {
        var b46 = new XElement("FL_46_UL_36_OrgSource");
        b46.Add(Elem("sourceCode", a.SourceCode));
        b46.Add(Elem(a.SourceRegistered ? "sourceRegistrationFact_1" : "sourceRegistrationFact_0"));
        b46.Add(Elem("fullName", Light(a.SourceFullName) ?? string.Empty));
        if (!string.IsNullOrWhiteSpace(a.SourceShortName)) b46.Add(Elem("shortName", Light(a.SourceShortName)!));
        if (!string.IsNullOrWhiteSpace(a.SourceLei)) b46.Add(Elem("sourceIdLei", a.SourceLei));
        b46.Add(Elem("sourceDateStart", DateOrEmpty(a.SourceDateStart)));
        b46.Add(Elem("regNum", string.IsNullOrWhiteSpace(a.SourceRegNum) ? "-" : Light(a.SourceRegNum)!));
        if (!string.IsNullOrWhiteSpace(a.SourceTaxNum))
        {
            var grp = new XElement("TaxNum_group_FL_46_UL_36_OrgSource",
                Elem("taxCode", a.SourceTaxCode),
                Elem("taxNum", Light(a.SourceTaxNum)!));
            b46.Add(grp);
        }
        b46.Add(Elem("sourceCreditInfoDate", a.SourceCreditInfoDate.ToString("yyyy-MM-dd", Invariant)));

        return new XElement("Source", b46);
    }

    // ================= Data — субъекты =================

    private static XElement BuildData(CreditApplication a)
    {
        var data = new XElement("Data");
        data.Add(BuildSubject(a, a.ApplicantKind, a.ApplicantFl, a.ApplicantUl, "1"));
        foreach (var g in a.Guarantors)
        {
            data.Add(BuildSubject(a, g.Kind, g.Fl, g.Ul, string.IsNullOrWhiteSpace(g.Role) ? "2" : g.Role));
        }
        return data;
    }

    private static XElement BuildSubject(CreditApplication a, SubjectKind kind, PersonData? fl, OrgData? ul, string role)
    {
        if (kind == SubjectKind.FL)
        {
            return new XElement("Subject_FL",
                BuildTitleFl(fl!), // сам BuildTitleFl создаёт элемент Title
                BuildEvents(a, role, isFl: true));
        }

        return new XElement("Subject_UL",
            BuildTitleUl(ul!), // сам BuildTitleUl создаёт элемент Title
            BuildEvents(a, role, isFl: false));
    }

    // ================= Title — физическое лицо =================

    private static XElement BuildTitleFl(PersonData p)
    {
        // FL_1_4_Group
        var name = new XElement("FL_1_Name",
            Elem("lastName", Light(p.LastName) ?? string.Empty),
            Elem("firstName", Light(p.FirstName) ?? string.Empty));
        if (!string.IsNullOrWhiteSpace(p.MiddleName)) name.Add(Elem("middleName", Light(p.MiddleName)!));

        var doc = new XElement("FL_4_Doc",
            Elem("countryCode", p.CountryCode),
            Elem("docCode", p.DocCode));
        if (!string.IsNullOrWhiteSpace(p.DocSeries)) doc.Add(Elem("docSeries", Light(p.DocSeries)!));
        doc.Add(Elem("docNum", string.IsNullOrWhiteSpace(p.DocNum) ? "-" : Light(p.DocNum)!));
        doc.Add(Elem("issueDate", DateOrEmpty(p.DocIssueDate)));
        if (!string.IsNullOrWhiteSpace(p.DocIssuer)) doc.Add(Elem("docIssuer", Light(p.DocIssuer)!));
        if (p.DocEndDate is not null) doc.Add(Elem("endDate", p.DocEndDate.Value.ToString("yyyy-MM-dd", Invariant)));
        doc.Add(Elem("foreignerCode", p.ForeignerCode));

        var group14 = new XElement("FL_1_4_Group", name, doc);

        // FL_2_5_Group
        var prevName = new XElement("FL_2_PrevName");
        if (p.HasPrevName)
        {
            prevName.Add(Elem("prevNameFlag_1"));
            prevName.Add(Elem("lastName", Light(p.PrevLastName) ?? string.Empty));
            prevName.Add(Elem("firstName", Light(p.PrevFirstName) ?? string.Empty));
            if (!string.IsNullOrWhiteSpace(p.PrevMiddleName)) prevName.Add(Elem("middleName", Light(p.PrevMiddleName)!));
            if (p.PrevNameDate is not null) prevName.Add(Elem("date", p.PrevNameDate.Value.ToString("yyyy-MM-dd", Invariant)));
        }
        else
        {
            prevName.Add(Elem("prevNameFlag_0"));
        }

        var prevDoc = new XElement("FL_5_PrevDoc");
        if (p.HasPrevDoc)
        {
            prevDoc.Add(Elem("prevDocFact_1"));
            prevDoc.Add(Elem("countryCode", p.PrevDocCountry));
            prevDoc.Add(Elem("docCode", p.PrevDocCode));
            if (!string.IsNullOrWhiteSpace(p.PrevDocSeries)) prevDoc.Add(Elem("docSeries", Light(p.PrevDocSeries)!));
            prevDoc.Add(Elem("docNum", string.IsNullOrWhiteSpace(p.PrevDocNum) ? "-" : Light(p.PrevDocNum)!));
            prevDoc.Add(Elem("issueDate", DateOrEmpty(p.PrevDocIssueDate)));
            if (!string.IsNullOrWhiteSpace(p.PrevDocIssuer)) prevDoc.Add(Elem("docIssuer", Light(p.PrevDocIssuer)!));
        }
        else
        {
            prevDoc.Add(Elem("prevDocFact_0"));
        }

        var title = new XElement("Title",
            group14,
            new XElement("FL_2_5_Group", prevName, prevDoc),
            new XElement("FL_3_Birth", Elem("birthDate", DateOrEmpty(p.BirthDate))));

        // FL_6_Tax — только если ИНН указан
        if (p.HasTax && !string.IsNullOrWhiteSpace(p.TaxNum))
        {
            var grp = new XElement("TaxNum_group_FL_6_Tax",
                Elem("taxCode", p.TaxCode),
                Elem("taxNum", Light(p.TaxNum)!));
            if (p.InnChecked is not null) grp.Add(Elem(p.InnChecked.Value ? "innChecked_1" : "innChecked_0"));
            title.Add(new XElement("FL_6_Tax", grp));
        }

        // FL_7_Social — только если СНИЛС указан
        if (p.HasSnils && !string.IsNullOrWhiteSpace(p.Snils))
        {
            title.Add(new XElement("FL_7_Social", Elem("socialNum", p.Snils!)));
        }

        return title;
    }

    // ================= Title — юридическое лицо =================

    private static XElement BuildTitleUl(OrgData o)
    {
        var name = new XElement("UL_1_Name",
            Elem("fullName", Light(o.FullName) ?? string.Empty),
            Elem("shortName", Light(o.ShortName) ?? string.Empty));
        if (!string.IsNullOrWhiteSpace(o.OtherName)) name.Add(Elem("otherName", Light(o.OtherName)!));
        if (o.NameChanged)
        {
            name.Add(Elem("change_1"));
            if (!string.IsNullOrWhiteSpace(o.PrevFullName)) name.Add(Elem("prevFull", Light(o.PrevFullName)!));
        }
        else
        {
            name.Add(Elem("change_0"));
        }

        var addr = new XElement("UL_2_Address", Elem("countryCode", o.CountryCode));
        if (!string.IsNullOrWhiteSpace(o.Street)) addr.Add(Elem("street", Light(o.Street)!));
        if (!string.IsNullOrWhiteSpace(o.House)) addr.Add(Elem("house", Light(o.House)!));
        if (!string.IsNullOrWhiteSpace(o.Apart)) addr.Add(Elem("apart", Light(o.Apart)!));
        if (!string.IsNullOrWhiteSpace(o.Email)) addr.Add(Elem("email", o.Email));
        addr.Add(Elem(o.ForeignerFact ? "foreignerFact_1" : "foreignerFact_0"));

        var title = new XElement("Title", name, addr);

        if (o.HasReg)
        {
            var reg = new XElement("UL_3_Reg", Elem("regNum", string.IsNullOrWhiteSpace(o.RegNum) ? "-" : Light(o.RegNum)!));
            if (!string.IsNullOrWhiteSpace(o.Lei)) reg.Add(Elem("lei", o.Lei));
            title.Add(reg);
        }

        if (o.HasTax)
        {
            var grp = new XElement("TaxNum_group_UL_4_Tax", Elem("taxCode", o.TaxCode));
            if (!string.IsNullOrWhiteSpace(o.TaxNum)) grp.Add(Elem("taxNum", Light(o.TaxNum)!));
            title.Add(new XElement("UL_4_Tax", grp));
        }

        return title;
    }

    // ================= Events — событие 1.1 + блок 55/45 =================

    private static XElement BuildEvents(CreditApplication a, string role, bool isFl)
    {
        var application = isFl ? BuildBlock55(a, role) : BuildBlock45(a, role);
        var evt = isFl
            ? new XElement("FL_Event_1_1", application)
            : new XElement("UL_Event_1_1", application);
        evt.SetAttributeValue("orderNum", 1UL);
        evt.SetAttributeValue("eventDateTime", EventDateTime(a.DateTimeDoc));
        evt.SetAttributeValue("operationCode", "A");
        return new XElement("Events", evt);
    }

    /// <summary>Блок 55 — сведения об обращении (ФЛ). Порядок элементов — строго по XSD.</summary>
    private static XElement BuildBlock55(CreditApplication a, string role) => BuildApplication(a, role, "FL_55_Application");

    /// <summary>Блок 45 — сведения об обращении (ЮЛ). Порядок элементов — строго по XSD.</summary>
    private static XElement BuildBlock45(CreditApplication a, string role) => BuildApplication(a, role, "UL_45_Application");

    private static XElement BuildApplication(CreditApplication a, string role, string blockName)
    {
        var x = new XElement(blockName, Elem("role", role));

        // sum + currency — оба или ни одного (sequence 0..1)
        if (!string.IsNullOrWhiteSpace(a.ApplicationSum) && !string.IsNullOrWhiteSpace(a.ApplicationCurrency))
        {
            x.Add(Elem("sum", a.ApplicationSum!));
            x.Add(Elem("currency", Light(a.ApplicationCurrency)!));
        }

        x.Add(Elem("uid", a.Uid));
        x.Add(Elem("applicationDate", a.ApplicationDate.ToString("yyyy-MM-dd", Invariant)));
        x.Add(Elem("sourceCode", a.SourceCode));
        x.Add(Elem("wayCode", string.IsNullOrWhiteSpace(a.WayCode) ? "-" : a.WayCode));

        if (a.ApprovalEndDate is not null) x.Add(Elem("approvalEndDate", a.ApprovalEndDate.Value.ToString("yyyy-MM-dd", Invariant)));
        if (a.StageEndDate is not null) x.Add(Elem("stageEndDate", a.StageEndDate.Value.ToString("yyyy-MM-dd", Invariant)));

        foreach (var pc in a.PurposeCodes.Where(c => !string.IsNullOrWhiteSpace(c)))
        {
            x.Add(Elem("purposeCode", pc));
        }

        x.Add(Elem("stageCode", a.StageCode));
        x.Add(Elem("stageDate", a.StageDate.ToString("yyyy-MM-dd", Invariant)));
        x.Add(Elem("applicationCode", string.IsNullOrWhiteSpace(a.ApplicationCode) ? "-" : a.ApplicationCode));

        if (!string.IsNullOrWhiteSpace(a.ApplicationNum)) x.Add(Elem("num", Light(a.ApplicationNum)!));

        // loanSum + loanCurrency — оба или ни одного (sequence 0..1)
        if (!string.IsNullOrWhiteSpace(a.LoanSum) && !string.IsNullOrWhiteSpace(a.LoanCurrency))
        {
            x.Add(Elem("loanSum", a.LoanSum!));
            x.Add(Elem("loanCurrency", Light(a.LoanCurrency)!));
        }

        x.Add(Elem(a.PlatformExist ? "platformExist_1" : "platformExist_0"));
        return x;
    }

    // ================= Вспомогательные =================

    /// <summary>Элемент с текстом.</summary>
    private static XElement Elem(string name, string value) => new(name, value);

    /// <summary>Элемент-признак (existType — пустая строка): &lt;name/&gt;.</summary>
    private static XElement Elem(string name) => new(name);

    /// <summary>Атрибут, если значение не пусто.</summary>
    private static XAttribute? IfNotNull(string name, string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new XAttribute(name, value);

    /// <summary>Дата или пустое значение ("-") для union emptyValueType|xs:date.</summary>
    private static string DateOrEmpty(DateOnly? d) =>
        d is null ? "-" : d.Value.ToString("yyyy-MM-dd", Invariant);

    /// <summary>eventDateTimeType: yyyy-MM-ddTHH:mm:ss±hh:mm (часовой пояс обязателен).</summary>
    private static string EventDateTime(DateTime dt)
    {
        if (dt.Kind == DateTimeKind.Unspecified) dt = dt.ToLocalTime();
        return dt.ToString("yyyy-MM-ddTHH:mm:sszzz", Invariant);
    }

    /// <summary>Приведение к виду *Light1 (заглавные, без краевых пробелов).</summary>
    private static string? Light(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim().ToUpperInvariant();
}
