using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Bison.Core.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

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


builder.Services.AddAuthentication().AddGitHub(options =>{
    options.ClientId = builder.Configuration["Authentication:GitHub:ClientId"]!;
    options.ClientSecret = builder.Configuration["Authentication:GitHub:ClientSecret"]!;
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
