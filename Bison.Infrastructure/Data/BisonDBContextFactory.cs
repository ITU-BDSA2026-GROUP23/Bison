using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

public class BisonDBContextFactory
    : IDesignTimeDbContextFactory<BisonDBContext>
{
    // Creates a database context for the EF Core tools, for example when running "dotnet ef migrations add".
    // Uses the BISONDBPATH environment variable, or bison.db in the temp folder if it is not set (week 5 requirement).
    public BisonDBContext CreateDbContext(string[] args)
    {
        var databasePath =
            Environment.GetEnvironmentVariable("BISONDBPATH");

        if (string.IsNullOrWhiteSpace(databasePath))
        {
            databasePath = Path.Combine(Path.GetTempPath(), "bison.db");
        }

        var options = new DbContextOptionsBuilder<BisonDBContext>()
            .UseSqlite($"Data Source={databasePath}")
            .Options;

        return new BisonDBContext(options);
    }
}