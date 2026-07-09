namespace InventoryOrderAPI.Common;

// Thrown by the Service layer for expected business-rule violations
// (e.g. insufficient stock) so the middleware can map them to 400s
// instead of 500s.
public class AppException : Exception
{
    public int StatusCode { get; }

    public AppException(string message, int statusCode = 400) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message, 404) { }
}
