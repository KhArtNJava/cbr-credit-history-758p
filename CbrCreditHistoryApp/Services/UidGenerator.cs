using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace CbrCreditHistoryApp.Services;

/// <summary>
/// Генерация УИД обращения по правилам Банка России
/// (Приложение 2 к Инструкции ЦБ 758-П) — по официальному референсу на Си
/// (www.cbr.ru, "Порядок формирования кредитной истории", uid.c):
/// 16 случайных байт с фиксированной версией (13-я hex = '1') и вариантом
/// (17-я hex ∈ {8,9,a,b}), формат 8-4-4-4-12 строчными hex-символами
/// и контрольным символом (calc_ctrl) в конце — всего 38 символов,
/// соответствует uidType схемы ТТ 5.1:
/// <c>[a-f0-9]{8}-[a-f0-9]{4}-1[a-f0-9]{3}-[ab89][a-f0-9]{3}-[a-f0-9]{12}-[a-f0-9]</c>.
/// </summary>
public static class UidGenerator
{
    /// <summary>Паттерн uidType из BKIApiCommonTypes.xsd (ТТ 5.1).</summary>
    public static readonly Regex Pattern = new(
        @"^[a-f0-9]{8}-[a-f0-9]{4}-1[a-f0-9]{3}-[ab89][a-f0-9]{3}-[a-f0-9]{12}-[a-f0-9]$",
        RegexOptions.Compiled);

    /// <summary>Создаёт новый УИД обращения (38 символов).</summary>
    public static string New()
    {
        var bytes = new byte[16];
        RandomNumberGenerator.Fill(bytes);

        // 13-я hex-цифра (старший ниббл 7-го байта) — версия '1'
        bytes[6] = (byte)(0x10 | (bytes[6] & 0x0F));
        // 17-я hex-цифра (старший ниббл 9-го байта) — вариант {8,9,a,b}
        bytes[8] = (byte)(new byte[] { 0x80, 0x90, 0xA0, 0xB0 }[RandomNumberGenerator.GetInt32(4)] | (bytes[8] & 0x0F));

        var hex = Convert.ToHexString(bytes).ToLowerInvariant(); // 32 hex-символа
        var first = $"{hex[0..8]}-{hex[8..12]}-{hex[12..16]}-{hex[16..20]}-{hex[20..32]}";
        return first + "-" + CalcCtrl(first);
    }

    /// <summary>
    /// Расчёт контрольного символа (calc_ctrl в референсе ЦБ):
    /// сумма произведений hex-цифр (0..9, a..f; прочерки пропускаются)
    /// на индексы, индекс увеличивается на 1 и сбрасывается в 1 при превышении 10;
    /// остаток от деления суммы на 16: 0-9 → '0'..'9', 10-15 → 'a'..'f'.
    /// </summary>
    public static char CalcCtrl(string firstPart)
    {
        int index = 1;
        long sum = 0;
        foreach (var c in firstPart)
        {
            int value;
            if (c is >= '0' and <= '9') value = c - '0';
            else if (c is >= 'a' and <= 'f') value = c - 'a' + 10;
            else continue; // прочерки
            sum += value * index;
            index++;
            if (index > 10) index = 1;
        }

        int r = (int)(sum % 16);
        return r < 10 ? (char)('0' + r) : (char)('a' + r - 10);
    }

    /// <summary>Проверка УИД по паттерну uidType и контрольному символу.</summary>
    public static bool IsValid(string? uid) =>
        uid is not null && Pattern.IsMatch(uid) && CalcCtrl(uid[..^2]) == uid[^1];
}
