namespace ManuPlan.ProductBOM.Helpers
{
    

    // → 404 Not Found
    public class NotFoundException : Exception
    {
        public NotFoundException(string message) : base(message) { }
    }

    // → 409 Conflict (duplicate / version already exists)
    public class ConflictException : Exception
    {
        public ConflictException(string message) : base(message) { }
    }

    // → 400 Bad Request (validation / bad input)
    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }
}
