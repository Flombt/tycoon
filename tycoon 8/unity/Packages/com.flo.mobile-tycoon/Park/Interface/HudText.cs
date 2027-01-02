using System;
using System.Globalization;
using System.Text;

namespace MobileTycoon.Park
{
    public static class HudText
    {
        static readonly NumberFormatInfo French = new NumberFormatInfo
        {
            NumberDecimalSeparator = ",",
            NumberGroupSeparator = "\u202f",
            NumberGroupSizes = new[] { 3 }
        };

        public static string Coins(long amount) => amount.ToString("N0", French);

        // Seuls les montants entiers perdent leur virgule. Aucun aller-retour par un flottant.
        public static string Cents(long cents) => cents % 100 == 0 ? Coins(cents / 100) :
            (cents / 100m).ToString("N2", French);
        public static string WalletCents(long cents) => Cents(cents);
        public static string Duration(double value) => value.ToString("0.###", French) + " s";
        public static string Factor(double value) => "×" + value.ToString("0.000#", French);
        public static string Seconds(float value) => value.ToString("0.00", French) + " s";
        public static string Decimal(float n) => n.ToString("0.#", French);
        public static string Average(float n) => n.ToString("0.00", French);
        public static string Cable(float n) => "Câble ×" + n.ToString("0.000", French);

        public static string Wallet(long amount)
        {
            if (amount < 1000000) return Coins(amount);
            decimal value = amount;
            int k = 0;
            while (value >= 1000 && k < 6) { k++; value /= 1000; }
            return (Math.Floor(value * 10) / 10).ToString("0.#", French)
                + (k switch { 2 => " M", 3 => " Md", 4 => " T", _ => " ×10" + 3 * k });
        }

        public const int NameLength = 24;     // as long as a game title, so a park is never named with half of it

        public static bool TryName(string value, out string name, out string reason)
        {
            name = "";
            reason = $"Entre un nom de 1 à {NameLength} caractères.";
            if (value == null || value.Length == 0) return false;
            foreach (char c in value)
            {
                if (char.IsControl(c) || c == '<' || c == '>' || c == '\u2028' || c == '\u2029')
                {
                    reason = "Retire les balises et sauts de ligne.";
                    return false;
                }
            }

            string normalized;
            try { normalized = value.Trim().Normalize(NormalizationForm.FormC); }
            catch (ArgumentException) { return false; }
            int[] starts = StringInfo.ParseCombiningCharacters(normalized);
            if (starts.Length == 0 || starts.Length > NameLength) return false;
            foreach (char c in normalized)
            {
                var category = char.GetUnicodeCategory(c);
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '\'' || c == '’' || c == '-' ||
                    c == '‐' || c == '‑' || category == UnicodeCategory.NonSpacingMark) continue;
                reason = "Ce caractère n’est pas accepté.";
                return false;
            }
            if (!char.IsLetterOrDigit(normalized[0]) &&
                char.GetUnicodeCategory(normalized[0]) == UnicodeCategory.NonSpacingMark) return false;
            name = normalized;
            reason = "";
            return true;
        }

    }
}
