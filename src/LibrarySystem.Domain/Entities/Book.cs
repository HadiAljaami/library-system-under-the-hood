namespace LibrarySystem.Domain.Entities;

public class Book
{
    public int      Id            { get; set; }
    public string   Title         { get; set; } = string.Empty;
    public int      AuthorId      { get; set; }
    public int      CategoryId    { get; set; }
    public string?  ISBN          { get; set; }
    public string?  Description   { get; set; }
    public string?  CoverImagePath { get; set; }
    public string   FilePath      { get; set; } = string.Empty;
    public long     FileSize      { get; set; }
    public string   Language      { get; set; } = "Arabic";
    public int?     PublishedYear { get; set; }
    public int      DownloadCount { get; set; }
    public bool     IsActive      { get; set; } = true;
    public DateTime CreatedAt     { get; set; }

    // Navigation (filled manually from JOIN queries)
    public string?  AuthorName    { get; set; }
    public string?  CategoryName  { get; set; }
    public double?  AverageRating { get; set; }
    public int      ReviewCount   { get; set; }
}
