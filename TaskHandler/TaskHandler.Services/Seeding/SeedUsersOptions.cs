namespace TaskHandler.Services.Seeding;

public class SeedUsersOptions
{
    public const string SectionName = "SeedUsers";

    public List<SeedUserOptions> Users { get; set; } = [];
}
