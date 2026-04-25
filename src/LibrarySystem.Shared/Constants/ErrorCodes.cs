namespace LibrarySystem.Shared.Constants;

public static class ErrorCodes
{
    // Auth
    public const string InvalidCredentials    = "INVALID_CREDENTIALS";
    public const string EmailAlreadyExists    = "EMAIL_ALREADY_EXISTS";
    public const string UsernameAlreadyExists = "USERNAME_ALREADY_EXISTS";
    public const string InvalidToken          = "INVALID_TOKEN";
    public const string TokenExpired          = "TOKEN_EXPIRED";
    public const string Unauthorized          = "UNAUTHORIZED";
    public const string Forbidden             = "FORBIDDEN";

    // Validation
    public const string ValidationError       = "VALIDATION_ERROR";
    public const string RequiredField         = "REQUIRED_FIELD";
    public const string InvalidFormat         = "INVALID_FORMAT";
    public const string TooShort              = "TOO_SHORT";
    public const string TooLong               = "TOO_LONG";
    public const string OutOfRange            = "OUT_OF_RANGE";

    // Resources
    public const string BookNotFound          = "BOOK_NOT_FOUND";
    public const string AuthorNotFound        = "AUTHOR_NOT_FOUND";
    public const string CategoryNotFound      = "CATEGORY_NOT_FOUND";
    public const string UserNotFound          = "USER_NOT_FOUND";
    public const string ReviewNotFound        = "REVIEW_NOT_FOUND";
    public const string ReviewAlreadyExists   = "REVIEW_ALREADY_EXISTS";

    // Files
    public const string FileNotFound          = "FILE_NOT_FOUND";
    public const string InvalidFileType       = "INVALID_FILE_TYPE";
    public const string FileTooLarge          = "FILE_TOO_LARGE";

    // General
    public const string InternalError         = "INTERNAL_ERROR";
    public const string NotFound              = "NOT_FOUND";
}
