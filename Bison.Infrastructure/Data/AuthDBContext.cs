using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public class AuthDBContext : IdentityDbContext
{
    // Database context for ASP.NET Core Identity (login accounts and passwords). It gets all its tables from IdentityDbContext.
    // It is a separate class from BisonDBContext, so the login code and our own data model stay apart (same SQLite file).
    public AuthDBContext(DbContextOptions<AuthDBContext> options)
        : base(options)
    {
        
    }
}
