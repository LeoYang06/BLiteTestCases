using BLite.Core;
using BLite.Core.Collections;
using BLite.Core.Metadata;

namespace DropOrphanCollectionsDataLossIssue;

/// <summary>
/// Full schema context (e.g., newer application version with Photos + People + FaceInstances).
/// </summary>
public partial class FullSchemaDbContext : DocumentDbContext
{
    public DocumentCollection<string, Photo> Photos { get; private set; } = null!;
    public DocumentCollection<string, Person> People { get; private set; } = null!;
    public DocumentCollection<string, FaceInstance> FaceInstances { get; private set; } = null!;

    public FullSchemaDbContext(string databasePath) : base(databasePath)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Photo>().ToCollection("photos").HasKey(x => x.Id);
        modelBuilder.Entity<Person>().ToCollection("people").HasKey(x => x.Id);
        modelBuilder.Entity<FaceInstance>().ToCollection("face_instances").HasKey(x => x.Id);
    }
}

/// <summary>
/// Subset schema context (e.g., older application build, read-only diagnostic tool, or Photos module).
/// Only declares the "photos" collection.
/// </summary>
public partial class SubsetSchemaDbContext : DocumentDbContext
{
    public DocumentCollection<string, Photo> Photos { get; private set; } = null!;

    public SubsetSchemaDbContext(string databasePath) : base(databasePath)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Photo>().ToCollection("photos").HasKey(x => x.Id);
    }
}

/// <summary>
/// Separate module context that only declares the "people" collection on the same database file.
/// </summary>
public partial class PeopleModuleDbContext : DocumentDbContext
{
    public DocumentCollection<string, Person> People { get; private set; } = null!;

    public PeopleModuleDbContext(string databasePath) : base(databasePath)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Person>().ToCollection("people").HasKey(x => x.Id);
    }
}
