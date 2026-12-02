using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;
using CbrCreditHistoryApp.Models;
using TT51 = CbrCreditHistoryApp.Models.TT51;

namespace CbrCreditHistoryApp.Services;

/// <summary>
/// Выгрузка обращения в XML строго по схеме ТТ 5.1 (версия 5.1) через сгенерированные
/// xscgen-классы (<c>Models/TT51/CbrCreditHistoryApp.Models.TT51.cs</c>,
/// пространство имён <c>CbrCreditHistoryApp.Models.TT51</c>) и <see cref="XmlSerializer"/>: корневой элемент <c>Document</c> (Main.xsd) →
/// <c>Source</c> (блок 46 — источник) → <c>Data</c> (субъекты: заявитель + поручители;
/// у каждого событие 1.1 <c>FL_Event_1_1</c>/<c>UL_Event_1_1</c>, operationCode="A",
/// с блоком 55/45).
/// Одно обращение — один XML-файл. Общий УИД у всех субъектов;
/// роль: заявитель "1" (заёмщик), поручитель "2".
/// </summary>
public static class ApplicationsXmlExporter
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly XmlSerializer Serializer = new(typeof(TT51.Document));
    private static readonly XmlWriterSettings WriterSettings = new()
    {
        Indent = true,
        IndentChars = "  ",
        // Явно UTF-8: декларация в XML совпадает с кодировкой, в которой отдаётся файл
        // (по умолчанию писатель в StringBuilder заявлял бы utf-16).
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
    };

    /// <summary>
    /// xscgen мапит <c>xs:date</c> на <see cref="System.DateTime"/>, а <see cref="XmlSerializer"/>
    /// пишет DateTime в форме «yyyy-MM-ddTHH:mm:ss». Для элементов, объявленных как <c>xs:date</c>
    /// (дата без времени), обрезаем временную часть; у <c>eventDateTime</c>/<c>dateTimeDoc</c>
    /// (<c>xs:dateTime</c> с обязательным часовым поясом) время и сдвиг сохраняются.
    /// </summary>
    private static readonly Regex XsdDateFix = new(
        @"(<(applicationDate|stageDate|approvalEndDate|stageEndDate|endDate|sourceCreditInfoDate|date)>)" +
        @"(\d{4}-\d{2}-\d{2})T\d{2}:\d{2}:\d{2}(?![+\-])",
        RegexOptions.Compiled);

    /// <summary>Формирует XML-документ ТТ 5.1 для одного обращения.</summary>
    public static string BuildXml(CreditApplication app)
    {
        // Пишем в MemoryStream (а не StringBuilder): тогда XmlWriter реально кодирует в UTF-8,
        // и декларация «encoding="utf-8"» соответствует фактической кодировке.
        using var ms = new MemoryStream();
        using (var writer = XmlWriter.Create(ms, WriterSettings))
        {
            Serializer.Serialize(writer, BuildDocument(app));
        }
        return XsdDateFix.Replace(Encoding.UTF8.GetString(ms.ToArray()), "$1$2");
    }

    // ================= Document — корневой элемент =================

    private static TT51.Document BuildDocument(CreditApplication a)
    {
        // subjectsCount — количество субъектов в Data; groupBlocksCount — количество групп блоков (событий)
        var doc = new TT51.Document
        {
            SchemaVersion = "5.1",
            RegNumberDoc = Light(a.RegNumberDoc) ?? a.RegNumberDoc,
            DateTimeDoc = AsLocal(a.DateTimeDoc),
            SubjectsCount = (ulong)a.SubjectsCount,
            GroupBlocksCount = (ulong)a.SubjectsCount,
            Source = new TT51.DocumentSource
            {
                Fl46Ul36OrgSource = BuildSource(a)
            },
            Data = BuildData(a)
        };

        var inn = Light(a.SourceTaxNum);
        if (inn is not null) doc.Inn = inn;
        var ogrn = Light(a.Ogrn);
        if (ogrn is not null) doc.Ogrn = ogrn;
        if (!string.IsNullOrWhiteSpace(a.SourceLei)) doc.SourceId = a.SourceLei;
        return doc;
    }

    // ================= Source — блок 46 (FL_46_UL_36_OrgSource) =================

    private static TT51.Fl46Ul36OrgSourceType BuildSource(CreditApplication a)
    {
        var s = new TT51.Fl46Ul36OrgSourceType
        {
            SourceCode = a.SourceCode,
            FullName = Light(a.SourceFullName) ?? string.Empty,
            SourceDateStart = DateOrEmpty(a.SourceDateStart),
            RegNum = string.IsNullOrWhiteSpace(a.SourceRegNum) ? "-" : Light(a.SourceRegNum)!,
            SourceCreditInfoDate = a.SourceCreditInfoDate.ToDateTime(TimeOnly.MinValue)
        };
        if (a.SourceRegistered) s.SourceRegistrationFact1 = string.Empty;
        else s.SourceRegistrationFact0 = string.Empty;

        if (!string.IsNullOrWhiteSpace(a.SourceShortName)) s.ShortName = Light(a.SourceShortName)!;
        if (!string.IsNullOrWhiteSpace(a.SourceLei)) s.SourceIdLei = a.SourceLei;
        if (!string.IsNullOrWhiteSpace(a.SourceTaxNum))
        {
            s.TaxNumGroupFl46Ul36OrgSource.Add(new TT51.Fl46Ul36OrgSourceTypeTaxNumGroupFl46Ul36OrgSource
            {
                TaxCode = a.SourceTaxCode,
                TaxNum = Light(a.SourceTaxNum)!
            });
        }
        return s;
    }

    // ================= Data — субъекты =================

    private static TT51.DocumentData BuildData(CreditApplication a)
    {
        var data = new TT51.DocumentData();
        AddSubject(data, a, a.ApplicantKind, a.ApplicantFl, a.ApplicantUl, "1");
        foreach (var g in a.Guarantors)
        {
            AddSubject(data, a, g.Kind, g.Fl, g.Ul, string.IsNullOrWhiteSpace(g.Role) ? "2" : g.Role);
        }
        return data;
    }

    private static void AddSubject(TT51.DocumentData data, CreditApplication a, SubjectKind kind,
        PersonData? fl, OrgData? ul, string role)
    {
        if (kind == SubjectKind.FL)
        {
            data.SubjectFl.Add(new TT51.DocumentDataSubjectFl
            {
                Title = BuildTitleFl(fl!),
                Events = BuildEventsFl(a, role)
            });
        }
        else
        {
            data.SubjectUl.Add(new TT51.DocumentDataSubjectUl
            {
                Title = BuildTitleUl(ul!),
                Events = BuildEventsUl(a, role)
            });
        }
    }

    // ================= Title — физическое лицо =================

    private static TT51.SubjectTitleDataFl BuildTitleFl(PersonData p)
    {
        var name = new TT51.Fl14GroupTypeFl1Name
        {
            LastName = Light(p.LastName) ?? string.Empty,
            FirstName = Light(p.FirstName) ?? string.Empty
        };
        if (!string.IsNullOrWhiteSpace(p.MiddleName)) name.MiddleName = Light(p.MiddleName)!;

        var doc = new TT51.Fl14GroupTypeFl4Doc
        {
            CountryCode = p.CountryCode,
            DocCode = p.DocCode,
            DocNum = string.IsNullOrWhiteSpace(p.DocNum) ? "-" : Light(p.DocNum)!,
            IssueDate = DateOrEmpty(p.DocIssueDate),
            ForeignerCode = p.ForeignerCode
        };
        if (!string.IsNullOrWhiteSpace(p.DocSeries)) doc.DocSeries = Light(p.DocSeries)!;
        if (!string.IsNullOrWhiteSpace(p.DocIssuer)) doc.DocIssuer = Light(p.DocIssuer)!;
        if (p.DocEndDate is not null)
        {
            doc.EndDate = p.DocEndDate.Value.ToDateTime(TimeOnly.MinValue);
            doc.EndDateSpecified = true;
        }

        var group14 = new TT51.Fl14GroupType { Fl1Name = name };
        group14.Fl4Doc.Add(doc);

        // FL_2_PrevName (блок 2)
        var prevName = new TT51.Fl25GroupTypeFl2PrevName();
        if (p.HasPrevName)
        {
            prevName.PrevNameFlag1 = string.Empty;
            prevName.LastName = Light(p.PrevLastName) ?? string.Empty;
            prevName.FirstName = Light(p.PrevFirstName) ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(p.PrevMiddleName)) prevName.MiddleName = Light(p.PrevMiddleName)!;
            if (p.PrevNameDate is not null)
            {
                prevName.Date = p.PrevNameDate.Value.ToDateTime(TimeOnly.MinValue);
                prevName.DateSpecified = true;
            }
        }
        else
        {
            prevName.PrevNameFlag0 = string.Empty;
        }

        // FL_5_PrevDoc (блок 5)
        var prevDoc = new TT51.Fl25GroupTypeFl5PrevDoc();
        if (p.HasPrevDoc)
        {
            prevDoc.PrevDocFact1 = string.Empty;
            prevDoc.CountryCode = p.PrevDocCountry;
            prevDoc.DocCode = p.PrevDocCode;
            if (!string.IsNullOrWhiteSpace(p.PrevDocSeries)) prevDoc.DocSeries = Light(p.PrevDocSeries)!;
            prevDoc.DocNum = string.IsNullOrWhiteSpace(p.PrevDocNum) ? "-" : Light(p.PrevDocNum)!;
            prevDoc.IssueDate = DateOrEmpty(p.PrevDocIssueDate);
            if (!string.IsNullOrWhiteSpace(p.PrevDocIssuer)) prevDoc.DocIssuer = Light(p.PrevDocIssuer)!;
        }
        else
        {
            prevDoc.PrevDocFact0 = string.Empty;
        }

        var group25 = new TT51.Fl25GroupType { Fl2PrevName = prevName };
        group25.Fl5PrevDoc.Add(prevDoc);

        var title = new TT51.SubjectTitleDataFl
        {
            Fl14Group = group14,
            Fl3Birth = new TT51.Fl3BirthType { BirthDate = DateOrEmpty(p.BirthDate) }
        };
        title.Fl25Group.Add(group25);

        // FL_6_Tax — только если ИНН указан
        if (p.HasTax && !string.IsNullOrWhiteSpace(p.TaxNum))
        {
            var grp = new TT51.Fl6TaxTypeTaxNumGroupFl6Tax
            {
                TaxCode = p.TaxCode,
                TaxNum = Light(p.TaxNum)!
            };
            if (p.InnChecked is not null)
            {
                if (p.InnChecked.Value) grp.InnChecked1 = string.Empty;
                else grp.InnChecked0 = string.Empty;
            }
            title.Fl6Tax.Add(new TT51.Fl6TaxType { TaxNumGroupFl6Tax = grp });
        }

        // FL_7_Social — только если СНИЛС указан
        if (p.HasSnils && !string.IsNullOrWhiteSpace(p.Snils))
        {
            title.Fl7Social = new TT51.Fl7SocialType { SocialNum = p.Snils! };
        }

        return title;
    }

    // ================= Title — юридическое лицо =================

    private static TT51.SubjectTitleDataUl BuildTitleUl(OrgData o)
    {
        var name = new TT51.Ul1NameType
        {
            FullName = Light(o.FullName) ?? string.Empty,
            ShortName = Light(o.ShortName) ?? string.Empty
        };
        if (!string.IsNullOrWhiteSpace(o.OtherName)) name.OtherName.Add(Light(o.OtherName)!);
        if (o.NameChanged)
        {
            name.Change1 = string.Empty;
            if (!string.IsNullOrWhiteSpace(o.PrevFullName)) name.PrevFull.Add(Light(o.PrevFullName)!);
        }
        else
        {
            name.Change0 = string.Empty;
        }

        var addr = new TT51.Ul2AddressType { CountryCode = o.CountryCode };
        if (!string.IsNullOrWhiteSpace(o.Street)) addr.Street = Light(o.Street)!;
        if (!string.IsNullOrWhiteSpace(o.House)) addr.House = Light(o.House)!;
        if (!string.IsNullOrWhiteSpace(o.Apart)) addr.Apart = Light(o.Apart)!;
        if (!string.IsNullOrWhiteSpace(o.Email)) addr.Email.Add(o.Email);
        if (o.ForeignerFact) addr.ForeignerFact1 = string.Empty;
        else addr.ForeignerFact0 = string.Empty;

        var title = new TT51.SubjectTitleDataUl { Ul1Name = name };
        title.Ul2Address.Add(addr);

        if (o.HasReg)
        {
            var reg = new TT51.Ul3RegType
            {
                RegNum = string.IsNullOrWhiteSpace(o.RegNum) ? "-" : Light(o.RegNum)!
            };
            if (!string.IsNullOrWhiteSpace(o.Lei)) reg.Lei = o.Lei;
            title.Ul3Reg = reg;
        }

        if (o.HasTax)
        {
            var grp = new TT51.Ul4TaxTypeTaxNumGroupUl4Tax { TaxCode = o.TaxCode };
            if (!string.IsNullOrWhiteSpace(o.TaxNum)) grp.TaxNum = Light(o.TaxNum)!;
            title.Ul4Tax.Add(grp);
        }

        return title;
    }

    // ================= Events — событие 1.1 + блок 55/45 =================

    private static TT51.SubjectEventDataFl BuildEventsFl(CreditApplication a, string role)
    {
        var evt = new TT51.FlEvent11Type
        {
            OrderNum = 1UL,
            EventDateTime = AsLocal(a.DateTimeDoc),
            OperationCode = "A",
            Fl55Application = BuildApplication55(a, role)
        };
        var events = new TT51.SubjectEventDataFl();
        events.FlEvent11.Add(evt);
        return events;
    }

    private static TT51.SubjectEventDataUl BuildEventsUl(CreditApplication a, string role)
    {
        var evt = new TT51.UlEvent11Type
        {
            OrderNum = 1UL,
            EventDateTime = AsLocal(a.DateTimeDoc),
            OperationCode = "A",
            Ul45Application = BuildApplication45(a, role)
        };
        var events = new TT51.SubjectEventDataUl();
        events.UlEvent11.Add(evt);
        return events;
    }

    /// <summary>Блок 55 — сведения об обращении (ФЛ). Порядок элементов — строго по XSD.</summary>
    private static TT51.Fl55ApplicationType BuildApplication55(CreditApplication a, string role)
    {
        var x = new TT51.Fl55ApplicationType
        {
            Role = role,
            Uid = a.Uid,
            ApplicationDate = a.ApplicationDate.ToDateTime(TimeOnly.MinValue),
            SourceCode = a.SourceCode,
            WayCode = string.IsNullOrWhiteSpace(a.WayCode) ? "-" : a.WayCode,
            StageCode = a.StageCode,
            StageDate = a.StageDate.ToDateTime(TimeOnly.MinValue),
            ApplicationCode = string.IsNullOrWhiteSpace(a.ApplicationCode) ? "-" : a.ApplicationCode
        };

        // sum + currency — оба или ни одного (sequence 0..1)
        if (!string.IsNullOrWhiteSpace(a.ApplicationSum) && !string.IsNullOrWhiteSpace(a.ApplicationCurrency))
        {
            x.Sum = decimal.Parse(a.ApplicationSum!, Invariant);
            x.SumSpecified = true;
            x.Currency = Light(a.ApplicationCurrency)!;
        }

        if (a.ApprovalEndDate is not null)
        {
            x.ApprovalEndDate = a.ApprovalEndDate.Value.ToDateTime(TimeOnly.MinValue);
            x.ApprovalEndDateSpecified = true;
        }
        if (a.StageEndDate is not null)
        {
            x.StageEndDate = a.StageEndDate.Value.ToDateTime(TimeOnly.MinValue);
            x.StageEndDateSpecified = true;
        }

        foreach (var pc in a.PurposeCodes.Where(c => !string.IsNullOrWhiteSpace(c)))
        {
            x.PurposeCode.Add(pc);
        }

        if (!string.IsNullOrWhiteSpace(a.ApplicationNum)) x.Num = Light(a.ApplicationNum)!;

        // loanSum + loanCurrency — оба или ни одного (sequence 0..1)
        if (!string.IsNullOrWhiteSpace(a.LoanSum) && !string.IsNullOrWhiteSpace(a.LoanCurrency))
        {
            x.LoanSum = decimal.Parse(a.LoanSum!, Invariant);
            x.LoanSumSpecified = true;
            x.LoanCurrency = Light(a.LoanCurrency)!;
        }

        if (a.PlatformExist) x.PlatformExist1 = string.Empty;
        else x.PlatformExist0 = string.Empty;
        return x;
    }

    /// <summary>Блок 45 — сведения об обращении (ЮЛ). Порядок элементов — строго по XSD.</summary>
    private static TT51.Ul45ApplicationType BuildApplication45(CreditApplication a, string role)
    {
        var x = new TT51.Ul45ApplicationType
        {
            Role = role,
            Uid = a.Uid,
            ApplicationDate = a.ApplicationDate.ToDateTime(TimeOnly.MinValue),
            SourceCode = a.SourceCode,
            WayCode = string.IsNullOrWhiteSpace(a.WayCode) ? "-" : a.WayCode,
            StageCode = a.StageCode,
            StageDate = a.StageDate.ToDateTime(TimeOnly.MinValue),
            ApplicationCode = string.IsNullOrWhiteSpace(a.ApplicationCode) ? "-" : a.ApplicationCode
        };

        // sum + currency — оба или ни одного (sequence 0..1)
        if (!string.IsNullOrWhiteSpace(a.ApplicationSum) && !string.IsNullOrWhiteSpace(a.ApplicationCurrency))
        {
            x.Sum = decimal.Parse(a.ApplicationSum!, Invariant);
            x.SumSpecified = true;
            x.Currency = Light(a.ApplicationCurrency)!;
        }

        if (a.ApprovalEndDate is not null)
        {
            x.ApprovalEndDate = a.ApprovalEndDate.Value.ToDateTime(TimeOnly.MinValue);
            x.ApprovalEndDateSpecified = true;
        }
        if (a.StageEndDate is not null)
        {
            x.StageEndDate = a.StageEndDate.Value.ToDateTime(TimeOnly.MinValue);
            x.StageEndDateSpecified = true;
        }

        foreach (var pc in a.PurposeCodes.Where(c => !string.IsNullOrWhiteSpace(c)))
        {
            x.PurposeCode.Add(pc);
        }

        if (!string.IsNullOrWhiteSpace(a.ApplicationNum)) x.Num = Light(a.ApplicationNum)!;

        // loanSum + loanCurrency — оба или ни одного (sequence 0..1)
        if (!string.IsNullOrWhiteSpace(a.LoanSum) && !string.IsNullOrWhiteSpace(a.LoanCurrency))
        {
            x.LoanSum = decimal.Parse(a.LoanSum!, Invariant);
            x.LoanSumSpecified = true;
            x.LoanCurrency = Light(a.LoanCurrency)!;
        }

        if (a.PlatformExist) x.PlatformExist1 = string.Empty;
        else x.PlatformExist0 = string.Empty;
        return x;
    }

    // ================= Вспомогательные =================

    /// <summary>Дата или пустое значение ("-") для union emptyValueType|xs:date.</summary>
    private static string DateOrEmpty(DateOnly? d) =>
        d is null ? "-" : d.Value.ToString("yyyy-MM-dd", Invariant);

    /// <summary>
    /// Приводит DateTime к Kind=Local (или из UTC в локальный), чтобы <see cref="XmlSerializer"/>
    /// записал обязательный для eventDateTimeType часовой пояс в форме «±hh:mm» (не «Z»),
    /// и обрывает дробные секунды: паттерн eventDateTimeType — строго «yyyy-MM-ddTHH:mm:ss±hh:mm» (25 символов).
    /// </summary>
    private static DateTime AsLocal(DateTime dt)
    {
        var local = dt.Kind == DateTimeKind.Local ? dt : dt.ToLocalTime();
        return new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, local.Second, DateTimeKind.Local);
    }

    /// <summary>Приведение к виду *Light1 (заглавные, без краевых пробелов).</summary>
    private static string? Light(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim().ToUpperInvariant();
}
