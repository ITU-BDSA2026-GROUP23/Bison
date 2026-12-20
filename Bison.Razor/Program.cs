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
var databasePath = Environment.GetEnvironmentVariable("BISONDBPATH");

if (string.IsNullOrEmpty(databasePath))
{
    databasePath = "./data/bison.db";//Path.Combine(Path.GetTempPath(), "bison.db");
}

builder.Services.AddSingleton<IObservationService, ObservationService>();
builder.Services.AddSingleton<IPostRepository, PostRepository>();
builder.Services.AddSingleton<ITaxonFilterService, TaxonFilterService>();
builder.Services.AddSingleton<IUserService, UserService>();

builder.Services.AddDbContextFactory<AuthDBContext>(options =>
    options.UseSqlite($"Data Source={databasePath}",
        sqlite => sqlite.MigrationsAssembly("Bison.Infrastructure")));

builder.Services.AddDbContextFactory<BisonDBContext>(options =>
    options.UseSqlite($"Data Source={databasePath}",
        sqlite => sqlite.MigrationsAssembly("Bison.Infrastructure")));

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
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.Run();

public partial class Program { }
