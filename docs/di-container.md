# Dependency Injection Container — شرح مفصّل

## ما هو الـ DI Container؟

بدلاً من كتابة:
```csharp
// يدوياً بدون DI — مكرّر ومعقّد
var dbFactory   = new DbConnectionFactory(connStr);
var userRepo    = new UserRepository(dbFactory);
var hasher      = new PasswordHasher();
var jwt         = new JwtProvider(secret);
var authService = new AuthService(userRepo, hasher, jwt);
```

نكتب:
```csharp
// مع DI Container
container.Register<IUserRepository, UserRepository>();
container.Register<IPasswordHasher, PasswordHasher>();
// ...
var authService = container.Resolve<AuthService>(); // يحل كل الـ dependencies تلقائياً
```

---

## كيف يعمل الـ Resolve (Reflection)

```csharp
private object CreateInstance(Type type)
{
    // 1. اقرأ الـ Constructor الأول
    var constructor = type.GetConstructors().First();

    // 2. اقرأ أنواع الـ Parameters
    // AuthService(IUserRepository, IPasswordHasher, IJwtProvider)
    var parameters = constructor.GetParameters();
    // → [IUserRepository, IPasswordHasher, IJwtProvider]

    // 3. حلّ كل parameter بشكل recursive
    var resolved = parameters.Select(p => Resolve(p.ParameterType)).ToArray();
    // → [UserRepository instance, PasswordHasher instance, JwtProvider instance]

    // 4. أنشئ الكائن
    return Activator.CreateInstance(type, resolved);
    // → AuthService { _users: UserRepository, _hasher: PasswordHasher, ... }
}
```

هذا بالضبط ما تفعله `Microsoft.Extensions.DependencyInjection` — لكن بشكل أكثر تعقيداً وميزات.

---

## أنواع الـ Lifetime

### Singleton (كائن واحد دائماً)
```csharp
container.RegisterSingleton<IJwtProvider>(new JwtProvider(secret));
// نفس الكائن في كل Resolve
```
يُستخدم لـ: DbConnectionFactory, JwtProvider, PasswordHasher

### Transient (كائن جديد في كل مرة)
```csharp
container.Register<IBookRepository, BookRepository>();
// كائن جديد في كل Resolve
```
يُستخدم لـ: Repositories, Services

### Scoped (كائن واحد لكل Request) — لم نُطبّقه هنا
في ASP.NET الحقيقي: كائن واحد لكل HTTP Request.
