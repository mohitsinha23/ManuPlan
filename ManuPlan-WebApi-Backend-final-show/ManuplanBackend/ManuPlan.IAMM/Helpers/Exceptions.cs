namespace ManuPlan.IAM.Helpers
{

    //404
    public class NotFoundException : Exception
    {
        public NotFoundException(string message) : base(message) { }
    }

    // → 409 Conflict (duplicate / already exists)
    public class ConflictException : Exception
    {
        public ConflictException(string message) : base(message) { }
    }

    // → 401 Unauthorized (bad credentials, inactive/suspended account, OTP issues)
    public class UnauthorizedException : Exception
    {
        public UnauthorizedException(string message) : base(message) { }
    }

    // → 400 Bad Request (validation / bad input)
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }
}
