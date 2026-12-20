using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Bison.Razor.Tests;

public class PostRepositoryTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly PostRepository repository;
    private readonly ServiceProvider serviceProvider;
    private readonly UserService userService;

    public PostRepositoryTests()
    {
        // in memory database, shared so the repository can see it
        string database = $"test_{Guid.NewGuid()};Mode=Memory;Cache=Shared";
        connection = new SqliteConnection($"Data Source={database}");
        connection.Open();

        var options = new DbContextOptionsBuilder<BisonDBContext>().UseSqlite(connection).Options;
        using var context = new BisonDBContext(options);
        context.Database.EnsureCreated();
        DbInitializer.SeedDatabase(context);

        var services = new ServiceCollection();
        services.AddDbContextFactory<BisonDBContext>(options =>
            options.UseSqlite(connection));

        serviceProvider = services.BuildServiceProvider();

        var factory = serviceProvider.GetRequiredService<IDbContextFactory<BisonDBContext>>();
        repository = new PostRepository(factory);
        userService = new UserService(factory);
    }

    public void Dispose()
    {
        serviceProvider.Dispose();
        connection.Dispose();
    }

    [Fact]
    public void GetObservations_FirstPage_Has32()
    {
        // Act
        var result = repository.GetObservations(1);

        // Assert
        Assert.Equal(32, result.Count);
    }

    [Fact]
    public void GetObservations_PageTwo_IsDifferentFromPageOne()
    {
        // Act
        var pageOne = repository.GetObservations(1).Select(o => o.PostId);
        var pageTwo = repository.GetObservations(2).Select(o => o.PostId);

        // Assert
        Assert.Empty(pageOne.Intersect(pageTwo));
    }

    [Fact]
    public void GetObservationsFromAuthor_OnlyGivesThatAuthor()
    {
        // Act
        var result = repository.GetObservationsFromAuthor("Roger Histand", 1);

        // Assert
        Assert.NotEmpty(result);
        Assert.All(result, o => Assert.Equal("Roger Histand", o.Author.Name));
    }

    [Fact]
    public void GetObservationsFromAuthor_UnknownAuthor_IsEmpty()
    {
        // Act
        var result = repository.GetObservationsFromAuthor("Nobody", 1);

        // Assert
        Assert.Empty(result);
    }


    private void CreateUser(string identityUserId, string username)
    {
        userService.SavePublicName(identityUserId, $"{username}@itu.dk", username);
    }

    [Fact]
    public void AddObservation_New_IsFirstOnPublicPage()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");

        // Act
        repository.AddObservation("A heron on the roof", "user-1", "heron_fan@itu.dk", null, null, license: null);

        // Assert
        var newest = repository.GetObservations(1)[0];
        Assert.Equal("A heron on the roof", newest.Text);
        Assert.Equal("heron_fan", newest.Author.Name);
    }

    [Fact]
    public void AddObservation_New_IsOnOwnPage()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");

        // Act
        repository.AddObservation("A heron on the roof", "user-1", "heron_fan@itu.dk", null, null, license: null);

        // Assert
        var result = repository.GetObservationsFromAuthor("heron_fan", 1);
        Assert.Single(result);
        Assert.Equal("A heron on the roof", result[0].Text);
    }

    [Fact]
    public void AddObservation_Picture_IsSaved()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        var picture = new byte[] { 137, 80, 78, 71 };

        // Act
        repository.AddObservation("A heron with a photo", "user-1", "heron_fan@itu.dk", picture, "image/png", license: "by_license.txt");

        // Assert
        var newest = repository.GetObservations(1)[0];
        Assert.Equal(picture, newest.ImageData);
        Assert.Equal("image/png", newest.ImageContentType);
    }

    [Fact]
    public void AddComment_Valid_IsShown()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = repository.GetObservations(1)[0].PostId;

        // Act
        repository.AddComment(observationId, "Nice spot!", "user-1", "heron_fan@itu.dk");

        // Assert
        var comments = repository.GetCommentsFromObservation(observationId);
        Assert.Single(comments);
        Assert.Equal("Nice spot!", comments[0].Text);
        Assert.Equal("heron_fan", comments[0].Author.Name);
    }

    [Fact]
    public void AddProposal_Valid_IsShown()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = repository.GetObservations(1)[0].PostId;

        // Act
        repository.AddProposal(observationId, 26, "I think it is a grey heron", "user-1", "heron_fan@itu.dk");

        // Assert
        var proposals = repository.GetProposalsFromObservation(observationId);
        Assert.Single(proposals);
        Assert.Equal("I think it is a grey heron", proposals[0].Text);
        Assert.Equal("Fiskehejre", proposals[0].Taxon.VernacularName);
    }

    [Fact]
    public void AddProposal_UnknownTaxon_Throws()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = repository.GetObservations(1)[0].PostId;

        // Act
        var act = () => repository.AddProposal(observationId, 999999, "Unknown bird", "user-1", "heron_fan@itu.dk");

        // Assert
        Assert.Throws<ArgumentException>(act);
        Assert.Empty(repository.GetProposalsFromObservation(observationId));
    }

    [Fact]
    public void ForgetUser_KeepObservations_ShowsDeletedUser()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = repository.GetObservations(1)[0].PostId;
        repository.AddObservation("My heron", "user-1", "heron_fan@itu.dk", null, null, license: null);
        repository.AddComment(observationId, "My comment", "user-1", "heron_fan@itu.dk");
        repository.AddProposal(observationId, 26, "My proposal", "user-1", "heron_fan@itu.dk");

        // Act
        repository.ForgetUser("user-1", keepObservations: true);

        // Assert
        var observation = repository.GetObservations(1).Single(o => o.Text == "My heron");
        Assert.Equal("deleted user", observation.Author.Name);
        Assert.Equal("", observation.Author.Email);
        Assert.Empty(repository.GetCommentsFromObservation(observationId));
        Assert.Empty(repository.GetProposalsFromObservation(observationId));
        Assert.Empty(repository.GetPostsFromIdentityUser("user-1"));
    }

    [Fact]
    public void ForgetUser_DeleteAll_RemovesPosts()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = repository.GetObservations(1)[0].PostId;
        repository.AddObservation("My heron", "user-1", "heron_fan@itu.dk", null, null, license: null);
        repository.AddComment(observationId, "My comment", "user-1", "heron_fan@itu.dk");
        repository.AddProposal(observationId, 26, "My proposal", "user-1", "heron_fan@itu.dk");

        // Act
        repository.ForgetUser("user-1", keepObservations: false);

        // Assert
        Assert.DoesNotContain(repository.GetObservations(1), o => o.Text == "My heron");
        Assert.Empty(repository.GetCommentsFromObservation(observationId));
        Assert.Empty(repository.GetObservationsFromAuthor("heron_fan", 1));
        Assert.Empty(repository.GetProposalsFromObservation(observationId));
        Assert.Null(userService.GetPublicName("user-1"));
    }

    [Fact]
    public void GetPosts_Proposal_HasTaxon()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = repository.GetObservations(1)[0].PostId;
        repository.AddProposal(observationId, 26, "My proposal", "user-1", "heron_fan@itu.dk");

        // Act
        var proposal = repository.GetPostsFromIdentityUser("user-1").OfType<Proposal>().Single();

        // Assert
        Assert.NotNull(proposal.Taxon);
        Assert.Equal("Fiskehejre", proposal.Taxon.VernacularName);
    }

    [Fact]
    public void AddObservation_SqlText_IsSavedAsText()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        var text = "Robert'); DROP TABLE Posts;--";
        var count = repository.GetAllObservations().Count;

        // Act
        repository.AddObservation(text, "user-1", "heron_fan@itu.dk", null, null, license: null);

        // Assert
        Assert.Equal(count + 1, repository.GetAllObservations().Count);
        Assert.Equal(text, repository.GetObservations(1)[0].Text);
    }

    [Fact]
    public void Search_SqlQuery_DeletesNothing()
    {
        // Arrange
        var count = repository.GetAllObservations().Count;

        // Act
        var result = repository.SearchObservations("' OR 1=1; DROP TABLE Posts;--", 1);

        // Assert
        Assert.Empty(result);
        Assert.Equal(count, repository.GetAllObservations().Count);
    }

    [Fact]
    public void ForgetUser_MultipleUsers_CanKeepObservations()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        CreateUser("user-2", "bird_fan");

        repository.AddObservation("My heron", "user-1", "heron_fan@itu.dk", null, null, license: null);

        repository.AddObservation("My sparrow", "user-2", "bird_fan@itu.dk", null, null, license: null);

        // Act
        repository.ForgetUser("user-1", keepObservations: true);
        repository.ForgetUser("user-2", keepObservations: true);

        // Assert
        var observations = repository.GetObservationsFromAuthor("deleted user", 1);

        Assert.Equal(2, observations.Count);
        Assert.Contains(observations, o => o.Text == "My heron");
        Assert.Contains(observations, o => o.Text == "My sparrow");

        Assert.All(observations, o =>
        {
            Assert.Equal("deleted user", o.Author.Name);
            Assert.Equal("", o.Author.Email);
            Assert.Null(o.Author.IdentityUserID);
        });

        Assert.Null(userService.GetPublicName("user-1"));
        Assert.Null(userService.GetPublicName("user-2"));
    }

    [Fact]
    public void ForgetUser_DeleteAll_PreservesOtherUsersPosts()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        CreateUser("user-2", "bird_fan");

        repository.AddObservation("My heron", "user-1", "heron_fan@itu.dk", null, null, license: null);
        repository.AddObservation("My sparrow", "user-2", "bird_fan@itu.dk", null, null, license: null);

        // Act
        repository.ForgetUser("user-1", keepObservations: false);

        // Assert
        Assert.Empty(repository.GetPostsFromIdentityUser("user-1"));

        var observations = repository.GetObservationsFromAuthor("bird_fan", 1);

        Assert.Single(observations);
        Assert.Equal("My sparrow", observations[0].Text);
        Assert.Equal("bird_fan", observations[0].Author.Name);
        Assert.Equal("bird_fan", userService.GetPublicName("user-2"));
    }

    [Fact]
    public void AddObservation_DifferentLicenses_AreSavedCorrectly()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        var picture = new byte[] { 137, 80, 78, 71 };

        // Act
        repository.AddObservation("First picture", "user-1", "heron_fan@itu.dk", picture, "image/png", license: "by_license.txt");

        repository.AddObservation("Second picture", "user-1", "heron_fan@itu.dk", picture, "image/png", license: "by-nc_license.txt");

        repository.AddObservation("Third picture", "user-1", "heron_fan@itu.dk", picture, "image/png", license: "by-nc-nd_license.txt");

        // Assert
        var observations = repository.GetObservationsFromAuthor("heron_fan", 1);

        Assert.Equal(3, observations.Count);
        Assert.Equal("by_license.txt", observations.Single(o => o.Text == "First picture").License);
        Assert.Equal("by-nc_license.txt", observations.Single(o => o.Text == "Second picture").License);
        Assert.Equal("by-nc-nd_license.txt", observations.Single(o => o.Text == "Third picture").License);
    }

    [Fact]
    public void AddComment_UnknownObservation_Throws()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = int.MaxValue;

        // Act
        var act = () => repository.AddComment(observationId, "Nice spot!", "user-1", "heron_fan@itu.dk");

        // Assert
        Assert.Throws<ArgumentException>(act);
        Assert.Empty(repository.GetPostsFromIdentityUser("user-1"));
    }

    [Fact]
    public void AddProposal_UnknownObservation_Throws()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = int.MaxValue;

        // Act
        var act = () => repository.AddProposal(observationId, 26, "A grey heron", "user-1", "heron_fan@itu.dk");

        // Assert
        Assert.Throws<ArgumentException>(act);
        Assert.Empty(repository.GetPostsFromIdentityUser("user-1"));
    }

    [Fact]
    public void SeedDatabase_RepeatedCalls_DoNotDuplicateData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<BisonDBContext>().UseSqlite(connection).Options;

        using var context = new BisonDBContext(options);

        var authors = context.Authors.Count();
        var posts = context.Posts.Count();
        var taxons = context.Taxons.Count();

        // Act
        DbInitializer.SeedDatabase(context);
        DbInitializer.SeedDatabase(context);

        // Assert
        Assert.Equal(authors, context.Authors.Count());
        Assert.Equal(posts, context.Posts.Count());
        Assert.Equal(taxons, context.Taxons.Count());
    }

    [Fact]
    public void AddObservation_ReopenDatabase_PreservesObservation()
    {
        // Arrange
        var databasePath = Path.Combine(Path.GetTempPath(), $"bison_test_{Guid.NewGuid()}.db");

        var options = new DbContextOptionsBuilder<BisonDBContext>().UseSqlite($"Data Source={databasePath};Pooling=False").Options;

        try
        {
            using (var context = new BisonDBContext(options))
            {
                context.Database.Migrate();
                DbInitializer.SeedDatabase(context);
            }

            var services = new ServiceCollection();

            services.AddDbContextFactory<BisonDBContext>(options => options.UseSqlite($"Data Source={databasePath};Pooling=False"));

            using (var provider = services.BuildServiceProvider())
            {
                var factory = provider.GetRequiredService<IDbContextFactory<BisonDBContext>>();

                var users = new UserService(factory);
                var posts = new PostRepository(factory);

                users.SavePublicName("user-1", "heron_fan@itu.dk", "heron_fan");

                posts.AddObservation("My persistent heron", "user-1", "heron_fan@itu.dk", null, null, license: null);
            }

            // Act
            using var reopenedContext = new BisonDBContext(options);
            DbInitializer.SeedDatabase(reopenedContext);

            // Assert
            var saved = reopenedContext.Posts.Include(p => p.Author).Single(p => p.Text == "My persistent heron");
            Assert.Equal("heron_fan", saved.Author.Name);
            Assert.Equal("heron_fan@itu.dk", saved.Author.Email);
        }
        finally
        {
            File.Delete(databasePath);
        }
    }

    [Fact]
    public void GetUserPosts_ContainsTaxonsLicensesAndObservationIds()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");
        int observationId = repository.GetObservations(1)[0].PostId;
        var picture = new byte[] { 137, 80, 78, 71 };

        repository.AddObservation("My heron", "user-1", "heron_fan@itu.dk", picture, "image/png", license: "by_license.txt", taxonId: 26);

        repository.AddComment(observationId, "My comment", "user-1", "heron_fan@itu.dk");

        repository.AddProposal(observationId, 26, "My proposal", "user-1", "heron_fan@itu.dk");

        var service = new ObservationService(repository, new TaxonFilterService());

        // Act
        var result = service.GetPostsFromIdentityUser("user-1");

        // Assert
        var observation = Assert.Single(result.Observations);
        Assert.Equal("Fiskehejre", observation.TaxonName);
        Assert.Equal(26, observation.TaxonId);
        Assert.Equal("by_license.txt", observation.License);

        var comment = Assert.Single(result.Comments);
        Assert.Equal(observationId, comment.ObservationId);

        var proposal = Assert.Single(result.Proposals);
        Assert.Equal(observationId, proposal.ObservationId);
        Assert.Equal(26, proposal.TaxonId);
    }

    [Fact]
    public void SearchObservations_TextMatch_ReturnsObservation()
    {
        // Act
        var result = repository.SearchObservations("spoonbills", 1);

        // Assert
        Assert.Contains(result, o => o.Text == "About 30 spoonbills at the lagoon, seen through the scope.");
    }

    [Fact]
    public void SearchObservations_AuthorMatch_ReturnsObservations()
    {
        // Act
        var result = repository.SearchObservations("Roger Histand", 1);

        // Assert
        Assert.NotEmpty(result);
        Assert.All(result, o => Assert.Equal("Roger Histand", o.Author.Name));
    }

    [Fact]
    public void SearchObservations_DifferentCase_ReturnsSameResults()
    {
        // Act
        var lowerCase = repository.SearchObservations("spoonbills", 1);
        var upperCase = repository.SearchObservations("SPOONBILLS", 1);

        // Assert
        Assert.NotEmpty(lowerCase);
        Assert.Equal(
            lowerCase.Select(o => o.PostId),
            upperCase.Select(o => o.PostId));
    }

    [Fact]
    public void SearchObservations_UnknownQuery_ReturnsEmpty()
    {
        // Act
        var result = repository.SearchObservations("nonexistent_xyz123", 1);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void SearchUsers_PartialUsername_ReturnsUser()
    {
        // Arrange
        CreateUser("user-1", "heron_fan");

        // Act
        var result = userService.SearchUsers("heron");

        // Assert
        Assert.Contains("heron_fan", result);
    }

    [Fact]
    public void SearchUsers_SeededAuthor_ReturnsAuthor()
    {
        // Act
        var result = userService.SearchUsers("rogER hist");

        // Assert
        Assert.Contains("Roger Histand", result);
    }

    [Fact]
    public void SearchUsers_UnknownUsername_ReturnsEmpty()
    {
        // Act
        var result = userService.SearchUsers("nonexistent_xyz123");

        // Assert
        Assert.Empty(result);
    }
}