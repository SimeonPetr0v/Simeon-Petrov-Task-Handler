using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskHandler.Data;
using TaskHandler.Data.Entities;
using TaskHandler.Services.Clients;
using TaskHandler.Services.Clients.Contracts;
using TaskHandler.Services.Common;
using TaskHandler.Services.Common.Contracts;
using TaskHandler.Services.Projects;
using TaskHandler.Services.Projects.Contracts;
using TaskHandler.Services.Projects.Members;
using TaskHandler.Services.Projects.Members.Contracts;
using TaskHandler.Services.Projects.Tasks;
using TaskHandler.Services.Projects.Tasks.Contracts;
using TaskHandler.Services.Seeding;
using TaskHandler.Services.Seeding.Contracts;
using TaskHandler.Services.TimeEntries;
using TaskHandler.Services.TimeEntries.Contracts;
using TaskHandler.Services.Timer;
using TaskHandler.Services.Timer.Contracts;
using TaskHandler.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.Password.RequiredLength = 8;
        options.Password.RequiredUniqueChars = 1;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.Configure<SeedUsersOptions>(
    builder.Configuration.GetSection(SeedUsersOptions.SectionName));
builder.Services.AddScoped<IUserSeeder, UserSeeder>();
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IProjectMemberService, ProjectMemberService>();
builder.Services.AddScoped<IProjectTaskService, ProjectTaskService>();
builder.Services.AddScoped<ITimeEntryService, TimeEntryService>();
builder.Services.AddScoped<ITimerService, TimerService>();
builder.Services.AddSingleton<IAppClock, BulgarianClock>();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.UseBulgarianModelBinding();
});

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var bulgarian = new CultureInfo("bg-BG", useUserOverride: false);
    options.DefaultRequestCulture = new RequestCulture(bulgarian);
    options.SupportedCultures = [bulgarian];
    options.SupportedUICultures = [bulgarian];
});

var app = builder.Build();

await app.PrepareDevelopmentDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

await app.RunAsync();
