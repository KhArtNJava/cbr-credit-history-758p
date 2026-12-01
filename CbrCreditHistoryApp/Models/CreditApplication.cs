namespace CbrCreditHistoryApp.Models;

/// <summary>Вид субъекта: физическое или юридическое лицо.</summary>
public enum SubjectKind
{
    FL, // физическое лицо
    UL  // юридическое лицо
}

/// <summary>Сведения о лице (заявитель или поручитель): ФИО/название + идентификация.</summary>
public class SubjectInfo
{
    public SubjectKind Kind { get; set; }

    /// <summary>ФЛ — фамилия, имя, отчество; ЮЛ — наименование организации.</summary>
    [System.ComponentModel.DataAnnotations.Required]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.RegularExpression(@"^\d{10}(\d{12})?$",
        ErrorMessage = "ИНН: 10 цифр (ФЛ) или 12 цифр (ЮЛ)")]
    public string Inn { get; set; } = string.Empty;

    // ----- ЮЛ -----
    [System.ComponentModel.DataAnnotations.RegularExpression(@"^\d{9}(\d{5})?$",
        ErrorMessage = "КПП: 9 цифр (без учета ОКПО)")]
    public string? Kpp { get; set; }

    [System.ComponentModel.DataAnnotations.RegularExpression(@"^\d{13}$",
        ErrorMessage = "ОГРН: 13 цифр")]
    public string? Ogrn { get; set; }

    // ----- ФЛ -----
    public string? Dob { get; set; }           // дата рождения (dd.MM.yyyy)
    public string? Passport { get; set; }      // серия и номер
    public string? PassportIssuer { get; set; } // кем выдан
    public string? PassportDate { get; set; }   // дата выдачи

    public string KindLabel => Kind == SubjectKind.FL ? "ФЛ" : "ЮЛ";
}

/// <summary>Поручитель по обращению: может быть и ФЛ, и ЮЛ.</summary>
public class Guarantor
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public SubjectInfo Info { get; set; } = new();

    /// <summary>Характер поручительства (солидарная/субсидиарная/доля) — свободный текст.</summary>
    public string? Scope { get; set; }
}

/// <summary>
/// Обращение в банк/кредитора за кредитом: заявитель (ФЛ или ЮЛ)
/// и необязательные поручители (каждый — ФЛ или ЮЛ).
/// Аналог: событие обращения (FL_Event/UL_Event) + блок поручительства в XML по ТТ 5.1.
/// </summary>
public class CreditApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTime Date { get; set; } = DateTime.Today;

    [System.ComponentModel.DataAnnotations.Required]
    public string BankName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    public string ProductType { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Range(0.01, double.MaxValue,
        ErrorMessage = "Сумма должна быть больше нуля")]
    public decimal Amount { get; set; }

    public string Currency { get; set; } = "RUB";

    [System.ComponentModel.DataAnnotations.Required]
    public SubjectInfo Applicant { get; set; } = new();

    public List<Guarantor> Guarantors { get; set; } = [];

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? ModifiedAt { get; set; }
}
