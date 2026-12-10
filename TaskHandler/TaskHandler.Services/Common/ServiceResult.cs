namespace TaskHandler.Services.Common;

public class ServiceResult
{
    protected ServiceResult(bool succeeded, string? error)
    {
        Succeeded = succeeded;
        Error = error;
    }

    public bool Succeeded { get; }

    public string? Error { get; }

    public static ServiceResult Success() => new(true, null);

    public static ServiceResult Failure(string error) => new(false, error);
}
