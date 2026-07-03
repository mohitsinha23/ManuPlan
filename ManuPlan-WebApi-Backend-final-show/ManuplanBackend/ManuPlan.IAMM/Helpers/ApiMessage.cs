namespace ManuPlan.IAM.Helpers
{
    public static class ApiMessages
    {
        // User Operations
        public const string UsersRetrievedSuccessfully = "Users fetched successfully!";
        public const string UserDirectoryRetrievedSuccessfully = "User directory fetched successfully!";
        public const string UserRetrievedSuccessfully = "User fetched successfully!";
        public const string UserAddedSuccessfully = "User added successfully!";
        public const string UserUpdatedSuccessfully = "User updated successfully!";
        public const string UserDeletedSuccessfully = "User deleted successfully!";
        public const string UserStatusUpdatedSuccessfully = "User status updated successfully!";
        public const string UserRoleUpdatedSuccessfully = "User role updated successfully!";

        // Password Operations
        public const string PasswordResetSuccessfully = "Password reset successfully!";
        public const string PasswordChangedSuccessfully = "Password changed successfully!";

        // Error Messages
        public const string CanOnlyChangeOwnPassword = "You can only change your own password.";

        public const string SuccessFullyLoggedOut = "Logged out successfully!";
        public const string LoginSuccessful = "Login successful!";
        public const string InvalidToken = "Invalid token!";

        public const string AuditLogFetch = "Audit logs fetched successfully!";
        public const string AuditLogNotFound = "Audit log not found!";
        public const string AuditLogAddedSuccessfully = "Audit log added successfully!";


    }
}