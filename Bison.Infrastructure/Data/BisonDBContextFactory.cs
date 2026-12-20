using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

public class BisonDBContextFactory
    : IDesignTimeDbContextFactory<BisonDBContext>
{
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