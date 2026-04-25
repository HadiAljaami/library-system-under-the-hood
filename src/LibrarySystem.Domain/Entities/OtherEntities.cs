namespace LibrarySystem.Domain.Entities;

public class Author
{
    public int      Id          { get; set; }
    public string   Name        { get; set; } = string.Empty;
    public string?  Bio         { get; set; }
    public string?  Nationality { get; set; }
    public DateTime CreatedAt   { get; set; }
    public int      BookCount   { get; set; } // filled from JOIN
}

public class Category
{
    public int     Id          { get; set; }
    public string  Name        { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int     BookCount   { get; set; } // filled from JOIN
}

public class Download
{
    public int      Id           { get; set; }
    public int      UserId       { get; set; }
    public int      BookId       { get; set; }
    public DateTime DownloadedAt { get; set; }
    public string?  IPAddress    { get; set; }

    // Navigation
    public string? BookTitle    { get; set; }
    public string? Username     { get; set; }
}

public class Review
{
    public int      Id         { get; set; }
    public int      UserId     { get; set; }
    public int      BookId     { get; set; }
    public byte     Rating     { get; set; }
    public string?  Comment    { get; set; }
    public bool     IsApproved { get; set; }
    public DateTime CreatedAt  { get; set; }

    // Navigation
    public string? Username    { get; set; }
    public string? BookTitle   { get; set; }
}
