namespace ManuPlan.Maintenance.Exceptions;

public class ValidationException : Exception
{
    public ValidationException(string message) : base(message) { }
}
