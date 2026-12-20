using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Bison.Core.Interfaces;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// The extra routes /obs and /obs/{author} show the same pages as / and /{author}.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddPageRouteModelConvention("/Public", model =>
    {
        model.Selectors.Add(new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel
            {
                Template = "obs",
                SuppressLinkGeneration = true
            }
        });
    });

    options.Conventions.AddPageRouteModelConvention("/UserTimeline", model =>
    {
        model.Selectors.Add(new SelectorModel
        {
            AttributeRouteModel = new AttributeRouteModel
            {
                Template = "obs/{author}",
                SuppressLinkGeneration = true
            }
        });
    });
});
// The database file comes from BISONDBPATH, or bison.db in the temp folder if it is not set.
var databasePath = Environment.GetEnvironmentVariable("BISONDBPATH");

if (string.IsNullOrWhiteSpace(databasePath))
{
    databasePath = Path.Combine(Path.GetTempPath(), "bison.db");
}

// Dependency injection: the pages ask for the interfaces, and get these classes.
// Singletons are safe here, because the services open a new database context for every call through the factory.
builder.Services.AddSingleton<IObservationService, ObservationService>();
builder.Services.AddSingleton<IPostRepository, PostRepository>();
builder.Services.AddSingleton<ITaxonFilterService, TaxonFilterService>();
builder.Services.AddSingleton<IUserService, UserService>();

// Both database contexts use the same SQLite file. The migrations are in the Bison.Infrastructure project.
builder.Services.AddDbContextFactory<AuthDBContext>(options =>
    options.UseSqlite($"Data Source={databasePath}",
        sqlite => sqlite.MigrationsAssembly("Bison.Infrastructure")));

builder.Services.AddDbContextFactory<BisonDBContext>(options =>
    options.UseSqlite($"Data Source={databasePath}",
        sqlite => sqlite.MigrationsAssembly("Bison.Infrastructure")));

// Login with ASP.NET Core Identity. The password rules are relaxed so the required test passwords
// "123456" and "password" are allowed.
    builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    options.Password.RequiredUniqueChars = 1;

    options.User.RequireUniqueEmail = true;

}).AddEntityFrameworkStores<AuthDBContext>();


// Login with GitHub (OAuth). The client id and secret come from user secrets or environment variables, never from the code.
// After login it asks GitHub for the user's emails and saves the primary, verified one, so we know which email the user has.
builder.Services.AddAuthentication().AddGitHub(options =>
{
    options.ClientId = builder.Configuration["Authentication:GitHub:ClientId"]!;
    options.ClientSecret = builder.Configuration["Authentication:GitHub:ClientSecret"]!;

    options.ClaimActions.MapJsonKey("github_username", "login");
    options.Scope.Add("user:email");

    options.Events.OnCreatingTicket = async context =>
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "https://api.github.com/user/emails");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", context.AccessToken);

        request.Headers.UserAgent.ParseAdd("Bison");

        using var response = await context.Backchannel.SendAsync(request);
        response.EnsureSuccessStatusCode();

        using var emails = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        foreach (var email in emails.RootElement.EnumerateArray())
        {
            if (email.GetProperty("primary").GetBoolean() &&
                email.GetProperty("verified").GetBoolean())
            {
                context.Identity!.AddClaim(new Claim(
                    "github_verified_email",
                    email.GetProperty("email").GetString()!));

                break;
            }
        }
    };
});

var app = builder.Build();

// On startup: create or update the database tables (migrations) and fill in the example data from DbInitializer.
using (var scope = app.Services.CreateScope())
{
    var authContext = scope.ServiceProvider
        .GetRequiredService<AuthDBContext>();

    var bisonContext = scope.ServiceProvider
        .GetRequiredService<BisonDBContext>();

    authContext.Database.Migrate();

    bisonContext.Database.Migrate();

    DbInitializer.SeedDatabase(bisonContext);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();

// Makes Program visible to the test project, so the API tests can start the app with WebApplicationFactory<Program>.
public partial class Program { }
