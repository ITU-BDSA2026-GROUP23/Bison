using Microsoft.EntityFrameworkCore;
using Models;
public class BisonDBContext : DbContext
{
    // Gets its settings (like which SQLite file to use) from outside, so tests can use a different database.
    public BisonDBContext(DbContextOptions<BisonDBContext> options) : base(options)
    {
    }

    
    public DbSet<Author> Authors { get; set; } = null!;
    public DbSet<Post> Posts { get; set; } = null!;
    public DbSet<Taxon> Taxons { get; set; } = null!;

    // Tells EF Core how to build the database tables: the primary keys, and that usernames and login ids are unique.
    // NOCASE makes "Peter" and "peter" count as the same name, so two users cannot get almost the same username.
    // All posts are stored in one table, and the PostType column says if a row is an Observation, Comment or Proposal.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Author>().HasKey(a => a.AuthorId);
        modelBuilder.Entity<Post>().HasKey(p => p.PostId);
        modelBuilder.Entity<Taxon>().HasKey(t => t.TaxonId);

        modelBuilder.Entity<Author>()
            .Property(a => a.Name)
            .UseCollation("NOCASE");

        modelBuilder.Entity<Author>()
            .HasIndex(a => a.Name)
            .IsUnique();

        modelBuilder.Entity<Author>()
            .HasIndex(a => a.IdentityUserID)
            .IsUnique();

        modelBuilder.Entity<Post>()
            .HasDiscriminator<string>("PostType")
            .HasValue<Observation>("Observation")
            .HasValue<Comment>("Comment")
            .HasValue<Proposal>("Proposal");
    }
}