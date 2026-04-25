namespace LibrarySystem.API.Core;

/// <summary>
/// IoC Container بسيط من الصفر — بديل Microsoft.Extensions.DependencyInjection.
///
/// كيف يعمل الـ DI الحقيقي؟
///   1. Registration: نُسجّل كل interface مع تنفيذه
///   2. Resolve: عند الطلب، يبحث عن التسجيل ويُنشئ الكائن
///   3. إذا الكائن يحتاج dependencies، يحلّها أيضاً بنفس الطريقة (recursion)
///
/// أنواع الـ Lifetime:
///   - Singleton: كائن واحد لكامل عمر التطبيق
///   - Transient: كائن جديد في كل مرة
///   (هنا نُطبّق Transient فقط للبساطة)
/// </summary>
public class Container
{
    // Dictionary يربط كل Type بـ Factory Function تُنشئه
    private readonly Dictionary<Type, Func<object>> _registrations = new();

    // ─── Registration ────────────────────────────────────────────
    /// <summary>
    /// سجّل Interface مع تنفيذه
    /// Register<IUserRepository, UserRepository>()
    /// </summary>
    public Container Register<TInterface, TImplementation>()
        where TImplementation : class, TInterface
    {
        _registrations[typeof(TInterface)] =
            () => CreateInstance(typeof(TImplementation));
        return this;
    }

    /// <summary>
    /// سجّل بـ Factory مخصصة (مفيد لـ Singleton أو عند الحاجة لـ config)
    /// Register<IJwtProvider>(() => new JwtProvider(secretKey))
    /// </summary>
    public Container Register<TInterface>(Func<TInterface> factory)
        where TInterface : class
    {
        _registrations[typeof(TInterface)] = () => factory()!;
        return this;
    }

    /// <summary>
    /// سجّل Singleton — نفس الكائن في كل مرة
    /// </summary>
    public Container RegisterSingleton<TInterface>(TInterface instance)
        where TInterface : class
    {
        _registrations[typeof(TInterface)] = () => instance;
        return this;
    }

    // ─── Resolution ──────────────────────────────────────────────
    public T Resolve<T>() => (T)Resolve(typeof(T));

    public object Resolve(Type type)
    {
        // هل هناك تسجيل مباشر؟
        if (_registrations.TryGetValue(type, out var factory))
            return factory();

        // محاولة الـ Auto-Resolution: إنشاء الكائن مع حل dependencies تلقائياً
        // هذا ما تفعله Microsoft DI بالضبط
        if (!type.IsAbstract && !type.IsInterface)
            return CreateInstance(type);

        throw new InvalidOperationException(
            $"Type '{type.Name}' is not registered in the container.");
    }

    /// <summary>
    /// ينشئ كائناً ويحل dependencies constructor تلقائياً عبر Reflection.
    ///
    /// كيف يعمل؟
    ///   1. يأخذ أول Constructor
    ///   2. يقرأ أنواع المعاملات (Parameters)
    ///   3. يحل كل معامل بالـ Resolve() (recursive)
    ///   4. يُنشئ الكائن مع هذه المعاملات
    /// </summary>
    private object CreateInstance(Type type)
    {
        var constructor = type.GetConstructors()
            .OrderByDescending(c => c.GetParameters().Length)
            .FirstOrDefault()
            ?? throw new InvalidOperationException($"No public constructor found for '{type.Name}'");

        var parameters = constructor.GetParameters()
            .Select(param => Resolve(param.ParameterType))
            .ToArray();

        return Activator.CreateInstance(type, parameters)
            ?? throw new InvalidOperationException($"Failed to create instance of '{type.Name}'");
    }
}
