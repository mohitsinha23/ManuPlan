namespace ManuPlan.CapacityPlanning.Helpers
{
    public class NotFoundException : Exception
    {
        public NotFoundException(string message)
            : base(message) { }
    }

    public class DuplicateEntryException : Exception
    {
        public DuplicateEntryException(string message)
            : base(message) { }
    }

    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message)
            : base(message) { }
    }

    public class ConflictException : Exception
    {
        public ConflictException(string message)
            : base(message) { }
    }

    public class ServiceUnavailableException : Exception
    {
        public ServiceUnavailableException(string message)
            : base(message) { }
    }
}
