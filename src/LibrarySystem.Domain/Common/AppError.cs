namespace LibrarySystem.Domain.Common;

/// <summary>
/// تمثل خطأً في النظام مع كود وصف قابل للإرسال للـ Client.
/// </summary>
public class AppError
{
    public string Code    { get; }
    public string Message { get; }
    public List<FieldError>? Details { get; }

    public AppError(string code, string message, List<FieldError>? details = null)
    {
        Code    = code;
        Message = message;
        Details = details;
    }

    // Factory methods للأخطاء الشائعة
    public static AppError NotFound(string code, string message)
        => new(code, message);

    public static AppError Unauthorized(string message = "غير مصرح لك بالوصول")
        => new(LibrarySystem.Shared.Constants.ErrorCodes.Unauthorized, message);

    public static AppError Forbidden(string message = "ليس لديك صلاحية")
        => new(LibrarySystem.Shared.Constants.ErrorCodes.Forbidden, message);

    public static AppError Validation(List<FieldError> details)
        => new(LibrarySystem.Shared.Constants.ErrorCodes.ValidationError,
               "بيانات غير صحيحة", details);

    public static AppError Internal(string message = "حدث خطأ داخلي")
        => new(LibrarySystem.Shared.Constants.ErrorCodes.InternalError, message);
}

/// <summary>
/// خطأ في حقل محدد — يُستخدم في نتائج الـ Validation
/// </summary>
public class FieldError
{
    public string Field   { get; }
    public string Message { get; }

    public FieldError(string field, string message)
    {
        Field   = field;
        Message = message;
    }
}
