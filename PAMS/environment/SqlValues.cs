using System.Globalization;

namespace PAMS.environment
{
    /// <summary>
    /// Turns the strings the forms hand around into typed SQL parameter values, so amounts and
    /// dates don't depend on how SQL Server parses text (or on the PC's regional settings).
    /// </summary>
    public static class SqlValues
    {
        /// <summary>Amount text as produced by NumericUpDown.Value.ToString() (current culture).</summary>
        public static decimal Money(string text)
        {
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal value) ||
                decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
                return value;
            throw new FormatException($"Invalid amount: '{text}'");
        }

        /// <summary>Dates are passed around as yyyy-MM-dd.</summary>
        public static DateTime Date(string text) =>
            DateTime.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static int Id(string text) => int.Parse(text, CultureInfo.InvariantCulture);

        public static int? OptionalId(string? text) =>
            string.IsNullOrWhiteSpace(text) ? null : Id(text);
    }
}
