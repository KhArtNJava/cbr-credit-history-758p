namespace CbrCreditHistoryApp.Models;

/// <summary>Вид субъекта: физическое или юридическое лицо.</summary>
public enum SubjectKind
{
    /// <summary>Физическое лицо (Subject_FL).</summary>
    FL = 0,

    /// <summary>Юридическое лицо (Subject_UL).</summary>
    UL = 1
}

/// <summary>
/// Обращение за кредитом по схеме ТТ 5.1 (версия 5.1).
/// Одно обращение — один XML-файл: корневой элемент <c>Document</c>
/// (Main.xsd) содержит:
/// <list type="bullet">
/// <item>источник — блок 46 <c>FL_46_UL_36_OrgSource</c> (банк/кредитор);</item>
/// <item>в <c>Data</c> — субъекты: заявитель + поручители (Subject_FL / Subject_UL),
/// у каждого событие 1.1 <c>FL_Event_1_1</c> / <c>UL_Event_1_1</c> (operationCode="A")
/// с блоком <c>FL_55_Application</c> / <c>UL_45_Application</c>.</item>
/// </list>
/// У всех субъектов обращения <b>общий УИД</b> и общие поля блока 55/45;
/// различается только роль: заявитель — role="1" (заёмщик), поручитель — role="2".
/// </summary>
public class CreditApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // ================= Document (корневой элемент) =================

    /// <summary>regNumberDoc — исходящий регистрационный номер документа (required, string256Light1).
    /// Если не заполнен — формируется автоматически: APP-<guid>.</summary>
    public string RegNumberDoc { get; set; } = string.Empty;

    /// <summary>dateTimeDoc — дата и время регистрации документа с часовым поясом (required, eventDateTimeType).</summary>
    public DateTime DateTimeDoc { get; set; } = DateTime.Now;

    /// <summary>ogrn — ОГРН источника (optional).</summary>
    public string? Ogrn { get; set; }

    // ================= Источник — блок 46 (FL_46_UL_36_OrgSource) =================

    /// <summary>sourceCode — код источника (refSourceType): 1 — кредитная организация, 2 — МФО, …</summary>
    public string SourceCode { get; set; } = "1";

    /// <summary>sourceRegistrationFact — признак регистрации источника (sourceRegistrationFact_0/1).</summary>
    public bool SourceRegistered { get; set; } = true;

    /// <summary>fullName — полное наименование источника (банк) (required, string512Light1).</summary>
    public string SourceFullName { get; set; } = string.Empty;

    /// <summary>shortName — сокращённое наименование (optional).</summary>
    public string? SourceShortName { get; set; }

    /// <summary>sourceIdLei — код LEI источника (optional); также пишется в атрибут Document@sourceID.</summary>
    public string? SourceLei { get; set; }

    /// <summary>sourceDateStart — дата начала деятельности источника (required, пусто = "-").</summary>
    public DateOnly? SourceDateStart { get; set; }

    /// <summary>regNum — регистрационный номер источника (required, пусто = "-").</summary>
    public string? SourceRegNum { get; set; }

    /// <summary>taxCode — код налогоплательщика (refTaxpayerType): 1 — ИНН РФ, 2 — иностранный.</summary>
    public string SourceTaxCode { get; set; } = "1";

    /// <summary>taxNum — ИНН источника (optional); также пишется в атрибут Document@inn.</summary>
    public string? SourceTaxNum { get; set; }

    /// <summary>sourceCreditInfoDate — дата кредитной информации (required, xs:date).</summary>
    public DateOnly SourceCreditInfoDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    // ================= Обращение — общие поля блока 55/45 (FL_55 / UL_45) =================

    /// <summary>sum — сумма обращения (optional, dec15p2 «dddddd.dd»); выгружается вместе с currency.</summary>
    public string? ApplicationSum { get; set; }

    /// <summary>currency — валюта (optional, 3 заглавные латинские буквы, напр. RUB); вместе с sum.</summary>
    public string? ApplicationCurrency { get; set; }

    /// <summary>uid — УИД обращения (required, uidType, 38 символов, алгоритм ЦБ).
    /// Общий для заявителя и всех поручителей. Генерируется автоматически, если пуст.</summary>
    public string Uid { get; set; } = string.Empty;

    /// <summary>applicationDate — дата обращения (required, xs:date).</summary>
    public DateOnly ApplicationDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    /// <summary>wayCode — способ подачи обращения (refAppealWayType): 6 — очно, 7 — через посредника, 8 — дистанционно;
    /// "-" — не заполнено (пустое значение).</summary>
    public string WayCode { get; set; } = "-";

    /// <summary>approvalEndDate — дата окончания рассмотрения (optional).</summary>
    public DateOnly? ApprovalEndDate { get; set; }

    /// <summary>stageEndDate — дата окончания стадии (optional).</summary>
    public DateOnly? StageEndDate { get; set; }

    /// <summary>purposeCode — цель обращения (refLoanGoalType), 0..n значений; напр. "2" — приобретение недвижимости.</summary>
    public List<string> PurposeCodes { get; set; } = [];

    /// <summary>stageCode — стадия рассмотрения (refAppealReviewStageType): 1 — на рассмотрении, 2 — одобрено,
    /// 3 — отказано, 4 — отозвано, 5 — договор заключён (required).</summary>
    public string StageCode { get; set; } = "1";

    /// <summary>stageDate — дата перехода в текущую стадию (required, xs:date).</summary>
    public DateOnly StageDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    /// <summary>applicationCode — код вида обращения (refAppealType): 6 — в кредитную организацию, 7 — в МФО, …;
    /// "-" — не заполнено (required-элемент, может быть пустым значением).</summary>
    public string ApplicationCode { get; set; } = "6";

    /// <summary>num — номер обращения (optional, string256Light1).</summary>
    public string? ApplicationNum { get; set; }

    /// <summary>loanSum — сумма одобренного займа (optional, dec15p2); выгружается вместе с loanCurrency.</summary>
    public string? LoanSum { get; set; }

    /// <summary>loanCurrency — валюта одобренного займа (optional).</summary>
    public string? LoanCurrency { get; set; }

    /// <summary>platformExist — признак подачи обращения с использованием финансовой платформы (required choice platformExist_0/1).</summary>
    public bool PlatformExist { get; set; }

    // ================= Субъекты (Data) =================

    /// <summary>Вид заявителя.</summary>
    public SubjectKind ApplicantKind { get; set; } = SubjectKind.FL;

    /// <summary>Заявитель — физическое лицо (титульная часть Subject_FL).</summary>
    public PersonData ApplicantFl { get; set; } = new();

    /// <summary>Заявитель — юридическое лицо (титульная часть Subject_UL).</summary>
    public OrgData ApplicantUl { get; set; } = new();

    /// <summary>Поручители. Каждый поручитель — отдельный Subject_FL/Subject_UL в том же Document
    /// со событием 1.1 и role="2" (поручитель), общий УИД обращения.</summary>
    public List<Guarantor> Guarantors { get; set; } = [];

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? ModifiedAt { get; set; }

    /// <summary>Количество субъектов в документе (заявитель + поручители) — атрибут Document@subjectsCount.</summary>
    public int SubjectsCount => 1 + Guarantors.Count;
}

/// <summary>
/// Сведения о физическом лице (титульная часть Subject_FL):
/// FL_1_4_Group (ФИО + текущий документ), FL_2_5_Group (прежнее ФИО / прежний документ),
/// FL_3_Birth (дата рождения), FL_6_Tax (ИНН), FL_7_Social (СНИЛС).
/// </summary>
public class PersonData
{
    // ===== FL_1_Name =====
    /// <summary>Фамилия (required, может быть пустым значением "-").</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>Имя (required, может быть пустым значением "-").</summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>Отчество (optional).</summary>
    public string? MiddleName { get; set; }

    // ===== FL_4_Doc =====
    /// <summary>countryCode — код страны по ОКСМ (3 цифры; 643 — Россия).</summary>
    public string CountryCode { get; set; } = "643";

    /// <summary>docCode — код документа (refIdentifyDocType): 21 — паспорт РФ, 31 — паспорт иностранного гражданина, …</summary>
    public string DocCode { get; set; } = "21";

    /// <summary>docSeries — серия (optional, 1–50 символов, заглавные).</summary>
    public string? DocSeries { get; set; }

    /// <summary>docNum — номер документа (required, пусто = "-").</summary>
    public string DocNum { get; set; } = string.Empty;

    /// <summary>issueDate — дата выдачи (required, пусто = "-").</summary>
    public DateOnly? DocIssueDate { get; set; }

    /// <summary>docIssuer — кем выдан (optional).</summary>
    public string? DocIssuer { get; set; }

    /// <summary>endDate — дата окончания срока действия (optional).</summary>
    public DateOnly? DocEndDate { get; set; }

    /// <summary>foreignerCode — код гражданства (refForeignerCodeType): 1 — только иностранное, 2 — РФ и иностранное, 3 — только РФ (required).</summary>
    public string ForeignerCode { get; set; } = "3";

    // ===== FL_2_PrevName (block FL_2) =====
    /// <summary>Признак: ФИО ранее изменялось (prevNameFlag_1), иначе prevNameFlag_0.</summary>
    public bool HasPrevName { get; set; }

    public string PrevLastName { get; set; } = string.Empty;
    public string PrevFirstName { get; set; } = string.Empty;
    public string? PrevMiddleName { get; set; }
    public DateOnly? PrevNameDate { get; set; }

    // ===== FL_5_PrevDoc (block FL_5) =====
    /// <summary>Признак: ранее имелся иной документ (prevDocFact_1), иначе prevDocFact_0.</summary>
    public bool HasPrevDoc { get; set; }

    public string PrevDocCountry { get; set; } = "643";
    public string PrevDocCode { get; set; } = "999";
    public string? PrevDocSeries { get; set; }
    public string PrevDocNum { get; set; } = string.Empty;
    public DateOnly? PrevDocIssueDate { get; set; }
    public string? PrevDocIssuer { get; set; }

    // ===== FL_3_Birth =====
    /// <summary>birthDate — дата рождения (required, пусто = "-").</summary>
    public DateOnly? BirthDate { get; set; }

    // ===== FL_6_Tax =====
    /// <summary>Признак: ИНН указан (тогда группа TaxNum_group_FL_6_Tax выгружается).</summary>
    public bool HasTax { get; set; }

    /// <summary>taxCode — 1 — ИНН РФ, 2 — иностранный (refTaxpayerType).</summary>
    public string TaxCode { get; set; } = "1";

    /// <summary>taxNum — ИНН (10 цифр для ФЛ).</summary>
    public string TaxNum { get; set; } = string.Empty;

    /// <summary>innChecked — проверен ли ИНН (innChecked_0/1); null — не выгружается.</summary>
    public bool? InnChecked { get; set; }

    // ===== FL_7_Social =====
    /// <summary>Признак: СНИЛС указан (тогда выгружается FL_7_Social).</summary>
    public bool HasSnils { get; set; }

    /// <summary>socialNum — СНИЛС (11 цифр, или пустое значение "-").</summary>
    public string? Snils { get; set; }
}

/// <summary>
/// Сведения о юридическом лице (титульная часть Subject_UL):
/// UL_1_Name, UL_2_Address, UL_3_Reg (optional), UL_4_Tax (optional).
/// </summary>
public class OrgData
{
    // ===== UL_1_Name =====
    /// <summary>fullName — полное наименование (required).</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>shortName — сокращённое наименование (required).</summary>
    public string ShortName { get; set; } = string.Empty;

    /// <summary>otherName — иное наименование (optional).</summary>
    public string? OtherName { get; set; }

    /// <summary>Признак: наименование ранее изменялось (change_1), иначе change_0.</summary>
    public bool NameChanged { get; set; }

    /// <summary>prevFull — прежнее наименование (optional, при change_1).</summary>
    public string? PrevFullName { get; set; }

    // ===== UL_2_Address =====
    /// <summary>countryCode — код страны по ОКСМ (required).</summary>
    public string CountryCode { get; set; } = "643";

    public string? Street { get; set; }
    public string? House { get; set; }
    public string? Apart { get; set; }
    public string? Email { get; set; }

    /// <summary>foreignerFact — признак иностранного юридического лица (foreignerFact_0/1, required choice).</summary>
    public bool ForeignerFact { get; set; }

    // ===== UL_3_Reg =====
    /// <summary>Признак: регистрационные сведения указываются (тогда выгружается UL_3_Reg).</summary>
    public bool HasReg { get; set; }

    /// <summary>regNum — регистрационный номер (ОГРН) (required внутри блока, пусто = "-").</summary>
    public string RegNum { get; set; } = string.Empty;

    /// <summary>lei — код LEI (optional).</summary>
    public string? Lei { get; set; }

    // ===== UL_4_Tax =====
    /// <summary>Признак: налоговые сведения указываются (тогда выгружается UL_4_Tax).</summary>
    public bool HasTax { get; set; }

    /// <summary>taxCode — 1 — ИНН РФ, 2 — иностранный (refTaxpayerType).</summary>
    public string TaxCode { get; set; } = "1";

    /// <summary>taxNum — ИНН (12 цифр для ЮЛ; optional внутри блока).</summary>
    public string? TaxNum { get; set; }
}

/// <summary>
/// Поручитель по обращению: отдельный Subject_FL/Subject_UL в том же Document,
/// событие 1.1, role="2" (поручитель), общий УИД обращения.
/// </summary>
public class Guarantor
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Вид поручителя.</summary>
    public SubjectKind Kind { get; set; } = SubjectKind.FL;

    /// <summary>Сведения — ФЛ.</summary>
    public PersonData Fl { get; set; } = new();

    /// <summary>Сведения — ЮЛ.</summary>
    public OrgData Ul { get; set; } = new();

    /// <summary>role — характер участия (refLoanAgreementsType): по умолчанию "2" — поручитель.</summary>
    public string Role { get; set; } = "2";

    /// <summary>Примечание (напр., характер поручительства: солидарное/субсидиарное) — информационное, в XML не выгружается.</summary>
    public string? Note { get; set; }

    /// <summary>Наименование поручителя (ФИО для ФЛ, название для ЮЛ) для отображения в интерфейсе.</summary>
    public string DisplayName =>
        Kind == SubjectKind.FL
            ? SubjectDisplay.DisplayNameFl(Fl)
            : (string.IsNullOrWhiteSpace(Ul.FullName) ? Ul.ShortName : Ul.FullName);

    /// <summary>ИНН поручителя для отображения.</summary>
    public string? DisplayInn =>
        Kind == SubjectKind.FL
            ? (Fl.HasTax ? Fl.TaxNum : null)
            : (Ul.HasTax ? Ul.TaxNum : null);
}

/// <summary>Вспомогательные методы отображения сведений о субъектах.</summary>
public static class SubjectDisplay
{
    /// <summary>ФИО физического лица (для списков и заголовков).</summary>
    public static string DisplayNameFl(PersonData p) =>
        string.Join(" ", new[] { p.LastName, p.FirstName, p.MiddleName }
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s!.Trim()));

    /// <summary>Наименование субъекта в зависимости от вида.</summary>
    public static string DisplayName(SubjectKind kind, PersonData? fl, OrgData? ul) =>
        kind == SubjectKind.FL && fl is not null
            ? DisplayNameFl(fl)
            : (ul is null ? string.Empty : (string.IsNullOrWhiteSpace(ul.FullName) ? ul.ShortName : ul.FullName));

    /// <summary>ИНН субъекта в зависимости от вида.</summary>
    public static string? DisplayInn(SubjectKind kind, PersonData? fl, OrgData? ul) =>
        kind == SubjectKind.FL && fl is not null
            ? (fl.HasTax ? fl.TaxNum : null)
            : (ul is null ? null : (ul.HasTax ? ul.TaxNum : null));
}
