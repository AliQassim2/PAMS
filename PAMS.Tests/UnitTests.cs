using System.Data;
using System.Security.Cryptography;
using System.Text;
using PAMS.environment;
using PAMS.Models;

namespace PAMS.Tests
{
    public class PasswordHasherTests
    {
        [Fact]
        public void Hash_then_verify_round_trips()
        {
            string stored = PasswordHasher.Hash("S3cret!");
            Assert.StartsWith("pbkdf2$100000$", stored);
            Assert.True(PasswordHasher.Verify("S3cret!", stored, out bool rehash));
            Assert.False(rehash);
        }

        [Fact]
        public void Wrong_password_fails()
        {
            string stored = PasswordHasher.Hash("S3cret!");
            Assert.False(PasswordHasher.Verify("s3cret!", stored, out _));
        }

        [Fact]
        public void Same_password_gets_a_different_salt_each_time()
        {
            Assert.NotEqual(PasswordHasher.Hash("same"), PasswordHasher.Hash("same"));
        }

        [Fact]
        public void Legacy_fixed_salt_hash_is_accepted_and_flagged_for_rehash()
        {
            // How the original app stored passwords.
            string legacy = Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes("admin"), Encoding.UTF8.GetBytes("say my name"), 10000, HashAlgorithmName.SHA256, 32));

            Assert.True(PasswordHasher.Verify("admin", legacy, out bool rehash));
            Assert.True(rehash);
            Assert.False(PasswordHasher.Verify("nope", legacy, out _));
        }

        [Theory]
        [InlineData("")]
        [InlineData("pbkdf2$abc$xx$yy")]
        [InlineData("pbkdf2$1000$not-base64$!!")]
        public void Malformed_stored_values_never_verify(string stored)
        {
            Assert.False(PasswordHasher.Verify("anything", stored, out _));
        }
    }

    public class LoginThrottleTests
    {
        [Fact]
        public void Locks_after_max_failures_and_unlocks_after_the_duration()
        {
            DateTime now = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
            var throttle = new LoginThrottle(() => now);

            for (int i = 0; i < LoginThrottle.MaxFailures - 1; i++)
                throttle.RecordFailure("ali");
            Assert.Null(throttle.LockedFor("ali"));

            throttle.RecordFailure("ali");
            Assert.NotNull(throttle.LockedFor("ALI")); // usernames compared case-insensitively

            now += LoginThrottle.LockDuration + TimeSpan.FromSeconds(1);
            Assert.Null(throttle.LockedFor("ali"));
        }

        [Fact]
        public void Success_resets_the_counter()
        {
            var throttle = new LoginThrottle();
            for (int i = 0; i < LoginThrottle.MaxFailures - 1; i++)
                throttle.RecordFailure("ali");
            throttle.RecordSuccess("ali");
            throttle.RecordFailure("ali");
            Assert.Null(throttle.LockedFor("ali"));
        }
    }

    public class TafqeetTests
    {
        [Theory]
        [InlineData(0, "صفر")]
        [InlineData(1, "واحد")]
        [InlineData(2, "اثنان")]
        [InlineData(11, "أحد عشر")]
        [InlineData(12, "اثنا عشر")]
        [InlineData(20, "عشرون")]
        [InlineData(21, "واحد وعشرون")]
        [InlineData(100, "مائة")]
        [InlineData(250, "مائتان وخمسون")]
        [InlineData(999, "تسعمائة وتسعة وتسعون")]
        [InlineData(1000, "ألف")]
        [InlineData(2000, "ألفان")]
        [InlineData(3000, "ثلاثة آلاف")]
        [InlineData(1250, "ألف ومائتان وخمسون")]
        [InlineData(15000, "خمسة عشر ألف")]
        [InlineData(250000, "مائتان وخمسون ألف")]
        [InlineData(1500000, "مليون وخمسمائة ألف")]
        [InlineData(2000000000, "ملياران")]
        public void Writes_numbers_in_arabic(long amount, string expected)
        {
            Assert.Equal(expected, Tafqeet.ToWords(amount));
        }

        [Fact]
        public void Dinar_text_wraps_the_words()
        {
            Assert.Equal("فقط خمسة آلاف دينار عراقي لا غير", Tafqeet.ToDinarText(5000m));
        }
    }

    public class ValidationTests
    {
        [Fact]
        public void Required_field_reports_its_name()
        {
            Assert.Contains("الاسم", Validation.Validate("", "الاسم", 1, 50));
        }

        [Fact]
        public void Valid_value_gives_empty_message()
        {
            Assert.Equal(string.Empty, Validation.Validate("مشروع", "الاسم", 1, 50));
        }

        [Fact]
        public void Too_long_value_is_rejected()
        {
            Assert.NotEqual(string.Empty, Validation.Validate(new string('x', 51), "الاسم", 1, 50));
        }

        [Fact]
        public void Character_check_rejects_quotes()
        {
            Assert.NotEqual(string.Empty, Validation.Validate("a'b", "الاسم", validateCharacters: true));
        }

        [Theory]
        [InlineData("abc", "abc", "يجب أن تكون كلمة المرور 6 أحرف على الأقل")]
        [InlineData("abcdef", "abcdeg", "كلمتا المرور غير متطابقتين")]
        [InlineData("abcdefg", "abcdefg", "")]
        public void New_password_rules(string password, string confirm, string expected)
        {
            Assert.Equal(expected, ChangePasswordForm.ValidateNewPassword(password, confirm));
        }
    }

    public class SmallLogicTests
    {
        [Fact]
        public void SqlValues_parse_typed_values()
        {
            Assert.Equal(new DateTime(2026, 3, 1), SqlValues.Date("2026-03-01"));
            Assert.Equal(1500m, SqlValues.Money("1500"));
            Assert.Equal(7, SqlValues.Id("7"));
            Assert.Null(SqlValues.OptionalId(""));
            Assert.Throws<FormatException>(() => SqlValues.Money("abc"));
        }

        [Theory]
        [InlineData(1000, 900, 100, false)]
        [InlineData(1000, 900, 101, true)]
        [InlineData(0, 0, 1, true)]
        public void Overspend_check(decimal allocated, decimal paid, decimal amount, bool exceeds)
        {
            Assert.Equal(exceeds, PaymentModel.ExceedsAllocation(allocated, paid, amount));
        }

        [Theory]
        [InlineData("0", UserRole.Admin, true)]
        [InlineData("2", UserRole.FinanceOfficer, true)]
        [InlineData("3", UserRole.Observer, false)]
        [InlineData("9", UserRole.Observer, false)] // unknown -> most restricted
        [InlineData("", UserRole.Observer, false)]
        public void User_type_maps_to_role(string type, UserRole role, bool canEdit)
        {
            var user = new UserModel { Type = type };
            Assert.Equal(role, user.Role);
            Assert.Equal(canEdit, user.Role.CanEdit());
        }

        [Fact]
        public void Backup_file_name_has_db_and_timestamp()
        {
            Assert.Equal("PAMS4_20261216_093005.bak",
                BackupService.BackupFileName("PAMS4", new DateTime(2026, 12, 16, 9, 30, 5)));
        }

        [Fact]
        public void Dashboard_totals()
        {
            var t = new DataTable();
            t.Columns.Add("AllocatedAmount", typeof(decimal));
            t.Columns.Add("Paid", typeof(decimal));
            t.Columns.Add("Received", typeof(decimal));
            t.Columns.Add("Remaining", typeof(decimal));
            t.Rows.Add(1000m, 400m, 100m, 600m);
            t.Rows.Add(500m, 700m, 0m, -200m);

            var totals = DashboardModel.Summarise(t);
            Assert.Equal(2, totals.Projects);
            Assert.Equal(1500m, totals.Allocated);
            Assert.Equal(1100m, totals.Paid);
            Assert.Equal(400m, totals.Remaining);
            Assert.Equal(1, totals.OverBudget);
        }
    }

    public class DataGridSearchTests
    {
        private static DataTable Sample()
        {
            var t = new DataTable();
            t.Columns.Add("Name", typeof(string));
            t.Columns.Add("Amount", typeof(decimal));
            t.Rows.Add("ترميم مدرسة النور", 25000000m);
            t.Rows.Add("حفر بئر ماء", 4000000m);
            t.Rows.Add("O'Brien [test] 50%", 1m);
            return t;
        }

        [Theory]
        [InlineData("مدرسة", 1)]
        [InlineData("4000000", 1)]
        [InlineData("O'Brien", 1)]
        [InlineData("[test]", 1)]
        [InlineData("50%", 1)]
        [InlineData("غير موجود", 0)]
        public void Row_filter_matches_any_column_and_escapes_special_characters(string text, int expected)
        {
            var table = Sample();
            table.DefaultView.RowFilter = PamsGrid.BuildRowFilter(table, text);
            Assert.Equal(expected, table.DefaultView.Count);
        }
    }
}
