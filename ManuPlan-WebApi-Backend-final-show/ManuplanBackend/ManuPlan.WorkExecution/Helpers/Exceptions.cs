namespace ManuPlan.WorkExecution.Helpers
{
    // 409 — Duplicate Entry
    public class DuplicateEntryException : Exception
    {
        public DuplicateEntryException(string message)
            : base(message) { }
    }

    // 422 — Business Rule Violation
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message)
            : base(message) { }
    }

    // 503 — Service Unavailable
    public class ServiceUnavailableException : Exception
    {
        public ServiceUnavailableException(string message)
            : base(message) { }
    }

    public class ConflictException : Exception
    {
        public ConflictException(string message)
            : base(message) { }
    }
}
