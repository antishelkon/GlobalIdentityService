namespace GlobalIdentityService.Authorization
{
    public static class Policies
    {
        public const string ManageUsers = nameof(ManageUsers);
        public const string SelfOrManageUsers = nameof(SelfOrManageUsers);
        public const string ManageRoles = nameof(ManageRoles);
        public const string ManagePrivileges = nameof(ManagePrivileges);
        public const string ManageApplications = nameof(ManageApplications);
        public const string AssignRoles = nameof(AssignRoles);
        public const string ViewAudit = nameof(ViewAudit);
    }
}
