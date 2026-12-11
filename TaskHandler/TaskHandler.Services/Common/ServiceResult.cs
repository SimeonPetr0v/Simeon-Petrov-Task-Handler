namespace TaskHandler.Services.Common;

public class ServiceResult
{
    protected ServiceResult(ServiceErrorKind errorKind, string? error)
    {
        ErrorKind = errorKind;
        Error = error;
    }

    public bool Succeeded => ErrorKind == ServiceErrorKind.None;

    public ServiceErrorKind ErrorKind { get; }

    public string? Error { get; }

    public static ServiceResult Success() => new(ServiceErrorKind.None, null);

    public static ServiceResult Failure(string error) => new(ServiceErrorKind.Validation, error);

    public static ServiceResult NotFound(string error) => new(ServiceErrorKind.NotFound, error);

    public static ServiceResult Forbidden(string error) => new(ServiceErrorKind.Forbidden, error);
}
