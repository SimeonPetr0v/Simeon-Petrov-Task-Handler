namespace TaskHandler.Services.Common;

public class ServiceResult<T> : ServiceResult
{
    private ServiceResult(bool succeeded, T? value, string? error)
        : base(succeeded, error)
    {
        Value = value;
    }

    public T? Value { get; }

    public static ServiceResult<T> Success(T value) => new(true, value, null);

    public static new ServiceResult<T> Failure(string error) => new(false, default, error);
}
