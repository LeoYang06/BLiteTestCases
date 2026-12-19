namespace DropOrphanCollectionsDataLossIssue;

public sealed class Photo
{
    public string Id { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public bool FaceScanned { get; set; }
}

public sealed class Person
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

public sealed class FaceInstance
{
    public string Id { get; set; } = string.Empty;
    public string PhotoId { get; set; } = string.Empty;
    public string PersonId { get; set; } = string.Empty;
}
