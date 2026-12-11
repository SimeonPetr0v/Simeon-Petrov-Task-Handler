namespace TaskHandler.Services.Common;

public class ServiceResult<T> : ServiceResult
{
    private ServiceResult(ServiceErrorKind errorKind, T? value, string? error)
        : base(errorKind, error)
    {
        Value = value;
    }

    public T? Value { get; }

    public static ServiceResult<T> Success(T value) => new(ServiceErrorKind.None, value, null);

    public static new ServiceResult<T> Failure(string error) => new(ServiceErrorKind.Validation, default, error);

    public static new ServiceResult<T> NotFound(string error) => new(ServiceErrorKind.NotFound, default, error);

    public static new ServiceResult<T> Forbidden(string error) => new(ServiceErrorKind.Forbidden, default, error);
}
