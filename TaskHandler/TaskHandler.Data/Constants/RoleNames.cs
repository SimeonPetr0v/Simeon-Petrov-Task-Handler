namespace TaskHandler.Data.Constants;

public static class RoleNames
{
    public const string Administrator = "Administrator";
    public const string Manager = "Manager";
    public const string Employee = "Employee";

    public static IReadOnlyList<string> All { get; } = [Administrator, Manager, Employee];
}
