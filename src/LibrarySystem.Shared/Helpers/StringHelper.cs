namespace LibrarySystem.Shared.Helpers;

public static class StringHelper
{
    public static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        var atIndex = email.IndexOf('@');
        if (atIndex <= 0) return false;
        var dotIndex = email.LastIndexOf('.');
        return dotIndex > atIndex + 1 && dotIndex < email.Length - 1;
    }

    public static bool HasUppercase(string text) => text.Any(char.IsUpper);
    public static bool HasDigit(string text)     => text.Any(char.IsDigit);
    public static bool HasSpecialChar(string text) => text.Any(c => !char.IsLetterOrDigit(c));
}
