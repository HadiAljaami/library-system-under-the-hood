using LibrarySystem.Domain.Common;
using LibrarySystem.Shared.Helpers;

namespace LibrarySystem.Application.Validation;

/// <summary>
/// Validation Engine بسيط من الصفر — بدلاً من FluentValidation.
/// يستخدم Builder Pattern لبناء قواعد التحقق بشكل سلسل.
/// </summary>
public class ValidationResult
{
    private readonly List<FieldError> _errors = new();
    public bool IsValid => _errors.Count == 0;
    public IReadOnlyList<FieldError> Errors => _errors.AsReadOnly();

    internal void AddError(string field, string message)
        => _errors.Add(new FieldError(field, message));

    public AppError? ToAppError()
        => IsValid ? null : AppError.Validation(_errors.ToList());
}

/// <summary>
/// Builder لقواعد حقل واحد — يُستخدم هكذا:
/// Validate.That("Email", dto.Email).NotEmpty().IsEmail().MaxLength(100);
/// </summary>
public class FieldValidator
{
    private readonly string           _field;
    private readonly string?          _value;
    private readonly ValidationResult _result;
    private bool _failed;

    internal FieldValidator(string field, string? value, ValidationResult result)
    {
        _field  = field;
        _value  = value;
        _result = result;
    }

    public FieldValidator NotEmpty(string? message = null)
    {
        if (_failed) return this;
        if (string.IsNullOrWhiteSpace(_value))
        {
            _result.AddError(_field, message ?? $"حقل {_field} مطلوب");
            _failed = true;
        }
        return this;
    }

    public FieldValidator MinLength(int min, string? message = null)
    {
        if (_failed || _value is null) return this;
        if (_value.Length < min)
        {
            _result.AddError(_field, message ?? $"يجب أن يكون {_field} {min} أحرف على الأقل");
            _failed = true;
        }
        return this;
    }

    public FieldValidator MaxLength(int max, string? message = null)
    {
        if (_failed || _value is null) return this;
        if (_value.Length > max)
        {
            _result.AddError(_field, message ?? $"يجب أن لا يتجاوز {_field} {max} حرف");
            _failed = true;
        }
        return this;
    }

    public FieldValidator IsEmail(string? message = null)
    {
        if (_failed || _value is null) return this;
        if (!StringHelper.IsValidEmail(_value))
        {
            _result.AddError(_field, message ?? "صيغة البريد الإلكتروني غير صحيحة");
            _failed = true;
        }
        return this;
    }

    public FieldValidator HasUppercase(string? message = null)
    {
        if (_failed || _value is null) return this;
        if (!StringHelper.HasUppercase(_value))
        {
            _result.AddError(_field, message ?? "يجب أن تحتوي كلمة المرور على حرف كبير واحد على الأقل");
            _failed = true;
        }
        return this;
    }

    public FieldValidator HasDigit(string? message = null)
    {
        if (_failed || _value is null) return this;
        if (!StringHelper.HasDigit(_value))
        {
            _result.AddError(_field, message ?? "يجب أن تحتوي كلمة المرور على رقم واحد على الأقل");
            _failed = true;
        }
        return this;
    }

    public FieldValidator Matches(Func<string, bool> predicate, string message)
    {
        if (_failed || _value is null) return this;
        if (!predicate(_value))
        {
            _result.AddError(_field, message);
            _failed = true;
        }
        return this;
    }
}

/// <summary>
/// Validator للأرقام الصحيحة
/// </summary>
public class IntFieldValidator
{
    private readonly string           _field;
    private readonly int?             _value;
    private readonly ValidationResult _result;
    private bool _failed;

    internal IntFieldValidator(string field, int? value, ValidationResult result)
    {
        _field  = field;
        _value  = value;
        _result = result;
    }

    public IntFieldValidator Required(string? message = null)
    {
        if (_value is null || _value <= 0)
        {
            _result.AddError(_field, message ?? $"حقل {_field} مطلوب");
            _failed = true;
        }
        return this;
    }

    public IntFieldValidator Between(int min, int max, string? message = null)
    {
        if (_failed || _value is null) return this;
        if (_value < min || _value > max)
        {
            _result.AddError(_field, message ?? $"يجب أن يكون {_field} بين {min} و {max}");
            _failed = true;
        }
        return this;
    }
}

/// <summary>
/// Entry point للـ Validation
/// الاستخدام: var v = new Validate(); v.That("Email", dto.Email).NotEmpty().IsEmail();
/// </summary>
public class Validate
{
    private readonly ValidationResult _result = new();

    public FieldValidator That(string field, string? value)
        => new(field, value, _result);

    public IntFieldValidator That(string field, int? value)
        => new(field, value, _result);

    public ValidationResult Result => _result;

    public AppError? GetError() => _result.ToAppError();
}
