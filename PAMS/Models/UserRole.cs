namespace PAMS.Models
{
    /// <summary>User types as stored in Users.Type.</summary>
    public enum UserRole : byte
    {
        Admin = 0,           // ادمن: everything
        ProjectsOfficer = 1, // مسؤول المشاريع: projects
        FinanceOfficer = 2,  // مسؤول المالي: payment and receipt vouchers
        Observer = 3         // مراقب: read-only
    }

    public static class UserRoleExtensions
    {
        public static bool CanEdit(this UserRole role) => role != UserRole.Observer;

        public static bool CanManageUsers(this UserRole role) => role == UserRole.Admin;

        public static string ArabicName(this UserRole role) => role switch
        {
            UserRole.Admin => "ادمن",
            UserRole.ProjectsOfficer => "مسؤول المشاريع",
            UserRole.FinanceOfficer => "مسؤول المالي",
            _ => "مراقب"
        };
    }
}
