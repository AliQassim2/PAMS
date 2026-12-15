namespace PAMS.environment
{
    /// <summary>
    /// تفقيط: writes an amount in Arabic words for printed vouchers,
    /// e.g. 1250 → "ألف ومائتان وخمسون". Whole dinars only (fractions are rounded).
    /// </summary>
    public static class Tafqeet
    {
        private static readonly string[] Ones =
        [
            "", "واحد", "اثنان", "ثلاثة", "أربعة", "خمسة", "ستة", "سبعة", "ثمانية", "تسعة", "عشرة",
            "أحد عشر", "اثنا عشر", "ثلاثة عشر", "أربعة عشر", "خمسة عشر", "ستة عشر", "سبعة عشر", "ثمانية عشر", "تسعة عشر"
        ];

        private static readonly string[] Tens =
            ["", "", "عشرون", "ثلاثون", "أربعون", "خمسون", "ستون", "سبعون", "ثمانون", "تسعون"];

        private static readonly string[] Hundreds =
            ["", "مائة", "مائتان", "ثلاثمائة", "أربعمائة", "خمسمائة", "ستمائة", "سبعمائة", "ثمانمائة", "تسعمائة"];

        // (value, singular, dual, plural for 3–10)
        private static readonly (long Value, string One, string Two, string Plural)[] Scales =
        [
            (1_000_000_000, "مليار", "ملياران", "مليارات"),
            (1_000_000, "مليون", "مليونان", "ملايين"),
            (1_000, "ألف", "ألفان", "آلاف"),
        ];

        public static string ToWords(decimal amount)
        {
            long n = (long)Math.Round(Math.Abs(amount), MidpointRounding.AwayFromZero);
            if (n == 0)
                return "صفر";
            if (n >= 1_000_000_000_000)
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount too large to write in words.");

            var parts = new List<string>();
            foreach (var (value, one, two, plural) in Scales)
            {
                int count = (int)(n / value);
                n %= value;
                if (count == 0) continue;
                parts.Add(count switch
                {
                    1 => one,
                    2 => two,
                    <= 10 => $"{Below1000(count)} {plural}",
                    _ => $"{Below1000(count)} {one}"
                });
            }
            if (n > 0)
                parts.Add(Below1000((int)n));

            string words = string.Join(" و", parts);
            return amount < 0 ? "سالب " + words : words;
        }

        /// <summary>Full voucher line: فقط ... دينار عراقي لا غير</summary>
        public static string ToDinarText(decimal amount) => $"فقط {ToWords(amount)} دينار عراقي لا غير";

        private static string Below1000(int n)
        {
            var parts = new List<string>();
            if (n >= 100)
            {
                parts.Add(Hundreds[n / 100]);
                n %= 100;
            }
            if (n >= 20)
            {
                // Arabic reads units before tens: 21 = واحد وعشرون
                if (n % 10 != 0)
                    parts.Add(Ones[n % 10]);
                parts.Add(Tens[n / 10]);
            }
            else if (n > 0)
            {
                parts.Add(Ones[n]);
            }
            return string.Join(" و", parts);
        }
    }
}
