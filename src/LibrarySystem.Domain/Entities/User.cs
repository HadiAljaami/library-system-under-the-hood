namespace LibrarySystem.Domain.Entities;

public class User
{
    public int      Id                  { get; set; }
    public string   Username            { get; set; } = string.Empty;
    public string   Email               { get; set; } = string.Empty;
    public string   PasswordHash        { get; set; } = string.Empty;
    public string   PasswordSalt        { get; set; } = string.Empty;
    public string   Role                { get; set; } = "User";
    public string?  RefreshToken        { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }
    public bool     IsActive            { get; set; } = true;
    public DateTime CreatedAt           { get; set; }
}
