namespace ManuPlan.IAM.Helpers
{
    
    public static class ErrorMessages
    {
        public const string UserNotFound       = "User not found!";
        public const string EmailExists        = "Email already exists!";
        public const string InvalidCredentials = "Invalid email or password!";
        public const string AccountInactive    = "User account is inactive!";
        public const string AccountSuspended   = "User account is Suspended!";
        public const string ResourceIdRequired = "ResourceID is required!";
        public const string OtpNotFound        = "OTP not found. Please login again.";
        public const string OtpExpired         = "OTP expired. Please login again.";
        public const string OtpInvalid         = "Invalid OTP.";
    }
}
