namespace AhmadShop.PL.Authorization
{
    public static class AppPolicies
    {
        public const string SuperAdminOnly = "SuperAdminOnly";
        public const string AdminOrSuperAdmin = "AdminOrSuperAdmin";
        public const string AllRoles = "AllRoles";
    }
}