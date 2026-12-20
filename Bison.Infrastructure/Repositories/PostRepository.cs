
using System;
using System.Collections.Generic;

using Models;
using Bison.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

public class PostRepository : IPostRepository
{
    private readonly IDbContextFactory<BisonDBContext> _factory;

    // Gets a factory instead of one database context, so every method can open its own short-lived context.
    public PostRepository(IDbContextFactory<BisonDBContext> factory)
    {
        _factory = factory;
    }

    // Returns one page (32) of all observations for the public timeline.
    public List <Observation> GetObservations(int page)
    {
        return LoadObservations(page);
    }

    // Returns every observation without pages, because the taxon filter has to look at all of them.
    public List <Observation> GetAllObservations()
    {
        return LoadObservations(null);
    }
    
    // Shared code for the two methods above: newest first, and only one page if a page number is given.
    // All taxons are loaded first so each taxon knows its parent, which the taxon filter needs.
    private List<Observation> LoadObservations(int? page)
    {
        using var context = _factory.CreateDbContext();
        context.Taxons.Load();

        IQueryable<Observation> query = context.Posts
            .OfType<Observation>()
            .Include(o => o.Author)
            .Include(o => o.Taxon)
            .OrderByDescending(o => o.TimeStamp);

        if (page.HasValue){
            query = query
                .Skip((Math.Max(1, page.Value) - 1) * 32)
                .Take(32);
        }
        return query.ToList();
    }

    // Returns one page (32) of the observations made by one user, for that user's own timeline.
    public List<Observation> GetObservationsFromAuthor(string author, int page)
    {
        using var context = _factory.CreateDbContext();
        return context.Posts
            .OfType<Observation>()
            .Include(o => o.Author)
            .Include(o => o.Taxon)
            .Where(o => o.Author.Name == author)
            .OrderByDescending(o => o.TimeStamp)
            .Skip((Math.Max(1, page) - 1) * 32)
            .Take(32)
            .ToList();
    }

    // Returns the observation with the given id (or an empty list), for the details page /ob/{id}.
    public List<Observation> GetObservationsFromId(int id, int page)
    {
        using var context = _factory.CreateDbContext();
        return context.Posts
            .OfType<Observation>()
            .Include(o => o.Author)
            .Include(o => o.Taxon)
            .Where(o => o.PostId == id)
            .ToList();
    }

    // Returns all comments on one observation, newest first, so they can be shown under it.
    public List<Comment> GetCommentsFromObservation(int observationId)
    {
        using var context = _factory.CreateDbContext();
        return context.Posts
            .OfType<Comment>()
            .Include(c => c.Author)
            .Where(c => c.Observation.PostId == observationId)
            .OrderByDescending(c => c.TimeStamp)
            .ToList();
    }

    // Returns all proposals on one observation with their taxon, newest first, so they can be shown under it.
    public List<Proposal> GetProposalsFromObservation(int observationId)
    {
        using var context = _factory.CreateDbContext();
        return context.Posts
            .OfType<Proposal>()
            .Include(p => p.Author)
            .Include(p => p.Taxon)
            .Where(p => p.Observation.PostId == observationId)
            .OrderByDescending(p => p.TimeStamp)
            .ToList();
    }

    // Finds observations whose text or author name contains the search word, newest first, 32 per page.
    // The search runs in memory (AsEnumerable) because EF Core cannot turn a case-insensitive Contains into SQL.
    public List<Observation> SearchObservations(string query, int page)
{
    using var context = _factory.CreateDbContext();

    return context.Posts
        .OfType<Observation>()
        .Include(o => o.Author)
        .Include(o => o.Taxon)
        .OrderByDescending(o => o.TimeStamp)
        .AsEnumerable()
        .Where(o => o.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                 || o.Author.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase))
        .Skip((Math.Max(1, page) - 1) * 32)
        .Take(32)
        .ToList();
}

    // Saves a new observation with an optional picture, license and taxon.
    // Throws if the user has no valid public username, so an email address is never shown as the author.
    public void AddObservation(string text, string identityUserID, string email, byte[]? imageData, string? imageContentType, string? license, int? taxonId = null)
    {
        using var context = _factory.CreateDbContext();
        var author = context.Authors.FirstOrDefault(a => a.IdentityUserID == identityUserID);

        if (author == null || string.IsNullOrWhiteSpace(author.Name) || author.Name.Contains("@"))
        {
            throw new InvalidOperationException("A valid public username is required.");
        }

        Taxon? taxon = null;

        if (taxonId.HasValue)
        {
            taxon = context.Taxons.FirstOrDefault(t => t.TaxonId == taxonId.Value)
                ?? throw new ArgumentException("Taxon not found.", nameof(taxonId));
        }

        var observation = new Observation
        {
            Text = text,
            Author = author,
            TimeStamp = DateTime.Now,
            ImageData = imageData,
            ImageContentType = imageContentType,
            License = license,
            Taxon = taxon
        };
        context.Posts.Add(observation);
        context.SaveChanges();
    }

    // Saves a new comment on an observation.
    // Throws if the observation does not exist or the user has no valid public username.
    public void AddComment(int observationId, string text, string identityUserID, string email)
    {
        using var context = _factory.CreateDbContext();

        var observation = context.Posts
            .OfType<Observation>()
            .FirstOrDefault(o => o.PostId == observationId)
            ?? throw new ArgumentException("Observation not found.", nameof(observationId));

        var author = context.Authors.FirstOrDefault(a => a.IdentityUserID == identityUserID);

        if (author == null || string.IsNullOrWhiteSpace(author.Name) || author.Name.Contains("@"))
        {
            throw new InvalidOperationException("A valid public username is required.");
        }

        var comment = new Comment
        {
            Text = text,
            Author = author,
            Observation = observation,
            TimeStamp = DateTime.Now
        };

        context.Posts.Add(comment);
        context.SaveChanges();
    }

    // Saves a new proposal for which taxon an observation shows.
    // Throws if the observation or taxon does not exist, or the user has no valid public username.
    public void AddProposal(int observationId, int taxonId, string text, string identityUserID, string email)
    {
        using var context = _factory.CreateDbContext();

        var observation = context.Posts
            .OfType<Observation>()
            .FirstOrDefault(o => o.PostId == observationId)
            ?? throw new ArgumentException("Observation not found.", nameof(observationId));

        var taxon = context.Taxons
            .FirstOrDefault(t => t.TaxonId == taxonId)
            ?? throw new ArgumentException("Taxon not found.");

        var author = context.Authors
            .FirstOrDefault(a => a.IdentityUserID == identityUserID);

        if (author == null || string.IsNullOrWhiteSpace(author.Name) || author.Name.Contains("@"))
        {
            throw new InvalidOperationException("A valid public username is required.");
        }

        var proposal = new Proposal
        {
            Text = text,
            Author = author,
            Observation = observation,
            Taxon = taxon,
            TimeStamp = DateTime.Now
        };

        context.Posts.Add(proposal);
        context.SaveChanges();
    }

    // Returns all observations, comments and proposals of one user for the About Me page,
    // so users can see all the data we store about them (GDPR).
    public List<Post> GetPostsFromIdentityUser(string identityUserId)
    {
        using var context = _factory.CreateDbContext();
        return context.Posts
            .Include(p => p.Author)
            .Include(p => (p as Proposal)!.Taxon)
            .Include(p => (p as Observation)!.Taxon)
            .Include(p => (p as Comment)!.Observation)
            .Include(p => (p as Proposal)!.Observation)
            .Where(p => p.Author.IdentityUserID == identityUserId)
            .OrderByDescending(p => p.TimeStamp)
            .ToList();
    }

    // Removes a user's personal data for the "Forget me!" button (GDPR).
    // Comments and proposals are always deleted. Observations are either deleted or kept under "deleted user".
    public void ForgetUser(string identityUserId, bool keepObservations)
    {
        using var context = _factory.CreateDbContext();

        var author = context.Authors
            .FirstOrDefault(a => a.IdentityUserID == identityUserId);

        if (author == null)
            return;

        var userPosts = context.Posts
            .Where(p => p.Author.AuthorId == author.AuthorId)
            .ToList();

        if (keepObservations)
        {
            var postsToDelete = userPosts
                .Where(p => p is Comment || p is Proposal)
                .ToList();

            context.Posts.RemoveRange(postsToDelete);

            var deletedAuthor = context.Authors
                .FirstOrDefault(a => a.Name == "deleted user");

            if (deletedAuthor == null)
            {
                author.Name = "deleted user";
                author.Email = "";
                author.IdentityUserID = null;
            }
            else
            {
                foreach (var observation in userPosts.OfType<Observation>())
                {
                    observation.Author = deletedAuthor;
                }

                context.ChangeTracker.DetectChanges();
                context.Authors.Remove(author);
            }
        }
        else
        {

            context.Posts.RemoveRange(userPosts);

            context.Authors.Remove(author);
        }

        context.SaveChanges();
    }

    // Returns all taxons, for example for the taxon list in the proposal form.
    // AsNoTracking makes it faster, because the taxons are only read and never changed here.
    public List<Taxon> GetTaxons()
    {
        using var context = _factory.CreateDbContext();
        return context.Taxons
            .AsNoTracking()
            .ToList();
    }
}
