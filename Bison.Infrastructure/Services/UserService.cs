using System.Text.RegularExpressions;
using Bison.Core.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

public class UserService : IUserService
{
    private readonly IDbContextFactory<BisonDBContext> _factory;

    // Usernames that are not allowed, because a user's timeline is at /<username> and these would clash with our pages.
    private static readonly HashSet<string> ReservedNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "AboutMe", "Search", "Ob", "Obs", "Identity",
            "Public", "UserTimeline", "Error"
        };

    // Gets a factory instead of one database context, so every method can open its own short-lived context.
    public UserService(IDbContextFactory<BisonDBContext> factory)
    {
        _factory = factory;
    }

    // Returns the usernames that contain the search word, sorted by name, for the search page.
    // "deleted user" and names with "@" are left out, so deleted users and email addresses are never shown.
    public List<string> SearchUsers(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return new List<string>();

        var term = query.Trim().ToLowerInvariant();

        using var context = _factory.CreateDbContext();

        return context.Authors
            .AsNoTracking()
            .Where(a => a.Name.ToLower() != "deleted user"
                && !a.Name.Contains("@")
                && a.Name.ToLower().Contains(term))
            .OrderBy(a => a.Name)
            .Select(a => a.Name)
            .ToList();
    }

    // Returns the public username of a logged-in user, or null if they have not chosen one yet.
    // Names with "@" count as not chosen, so an email address is never used as a public name.
    public string? GetPublicName(string identityUserId)
    {
        using var context = _factory.CreateDbContext();

        return context.Authors
            .AsNoTracking()
            .Where(a => a.IdentityUserID == identityUserId
                     && !a.Name.Contains("@"))
            .Select(a => a.Name)
            .SingleOrDefault();
    }

    // Saves the user's public username and email, and creates the author if it does not exist yet.
    // Returns null if it worked, or an error message the page can show if the name is invalid, reserved or taken.
    // Error code 2067 is SQLite's "unique" error, which happens if two users take the same name at the same time.
    public string? SavePublicName(string identityUserId, string email, string publicName)
    {
        var name = publicName.Trim();

        if (!Regex.IsMatch(name, @"\A[A-Za-z0-9_-]{3,30}\z"))
            return "Use 3–30 letters, numbers, underscores, or hyphens.";

        if (ReservedNames.Contains(name))
            return "That username is reserved. Please choose another.";

        using var context = _factory.CreateDbContext();
        
        var normalizedName = name.ToLowerInvariant();

        var usernameTaken = context.Authors.Any(a =>
            a.Name.ToLower() == normalizedName &&
            a.IdentityUserID != identityUserId);

        if (usernameTaken)
            return "That username is already taken.";

        var author = context.Authors
            .SingleOrDefault(a => a.IdentityUserID == identityUserId);

        if (author == null)
        {
            author = new Author { IdentityUserID = identityUserId };
            context.Authors.Add(author);
        }

        author.Name = name;
        author.Email = email;

        try
        {
            context.SaveChanges();
            return null;
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            return "This username is already taken.";
        }
    }

    // Returns true if any user already has this username, ignoring upper and lower case.
    public bool IsUsernameTaken(string username)
    {
        using var context = _factory.CreateDbContext();

        var name = username.Trim().ToLowerInvariant();

        return context.Authors.Any(a => a.Name.ToLower() == name);
    }
}