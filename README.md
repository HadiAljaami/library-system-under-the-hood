# 📚 Library System — Built From Scratch

> **مشروع تعليمي** يهدف إلى بناء نظام مكتبة كامل باستخدام ASP.NET Core **بدون أي مكتبات جاهزة**،  
> لفهم كيف تعمل الأنظمة الحقيقية تحت الغطاء (Under the Hood).

---

## 🎯 هدف المشروع

معظم المطورين يستخدمون مكتبات مثل EF Core وIdentity وAutoMapper دون أن يفهموا ما تفعله بالضبط.  
هذا المشروع يُجيب على أسئلة مهمة:

- كيف يعمل **Routing** فعلاً داخل ASP.NET؟
- كيف يُخزَّن الـ **Password** بأمان؟
- كيف يُبنى **JWT** من الصفر؟
- كيف يعمل **Dependency Injection Container**؟
- كيف تُعالَج **الأخطاء** بشكل موحّد؟
- كيف تُكتَب **SQL Queries** بدون ORM؟

---

## 🚫 ما لن نستخدمه (وسنبنيه بأنفسنا)

| المكتبة الجاهزة | ما سنبنيه بدلاً عنها |
|---|---|
| `Entity Framework Core` | Raw SQL مع `SqlClient` + Repository Pattern |
| `ASP.NET Identity` | Password Hashing + JWT + Roles يدوياً |
| `AutoMapper` | Manual Mapper باستخدام Extension Methods |
| `Microsoft DI` | IoC Container بسيط من الصفر |
| `ASP.NET Routing` | Middleware-based Router يدوي |
| `FluentValidation` | Validation Engine مخصص |
| `MediatR` | لا نحتاجها — طبقات واضحة تكفي |

---

## 🏗️ المعمارية — Layered Architecture

```
LibrarySystem/
│
├── src/
│   ├── LibrarySystem.API/              ← نقطة الدخول — HTTP Pipeline يدوي
│   │   ├── Core/
│   │   │   ├── AppBuilder.cs           ← بناء التطبيق بدون WebApplication.CreateBuilder
│   │   │   ├── Router.cs               ← Routing يدوي
│   │   │   └── Container.cs            ← IoC Container بسيط
│   │   ├── Middleware/
│   │   │   ├── AuthMiddleware.cs       ← التحقق من JWT
│   │   │   ├── ErrorMiddleware.cs      ← معالجة الأخطاء الموحدة
│   │   │   └── LoggingMiddleware.cs    ← تسجيل الطلبات
│   │   └── Endpoints/
│   │       ├── AuthEndpoints.cs
│   │       ├── BookEndpoints.cs
│   │       ├── AuthorEndpoints.cs
│   │       ├── CategoryEndpoints.cs
│   │       └── ReviewEndpoints.cs
│   │
│   ├── LibrarySystem.Application/      ← منطق الأعمال + Validation + Mapping
│   │   ├── Services/
│   │   │   ├── AuthService.cs
│   │   │   ├── BookService.cs
│   │   │   ├── AuthorService.cs
│   │   │   ├── CategoryService.cs
│   │   │   └── ReviewService.cs
│   │   ├── Validation/
│   │   │   ├── Validator.cs            ← Base Validator Engine
│   │   │   ├── RegisterValidator.cs
│   │   │   └── BookValidator.cs
│   │   ├── Mapping/
│   │   │   └── MappingExtensions.cs    ← ToDto() / ToEntity() بدون AutoMapper
│   │   └── DTOs/
│   │       ├── Auth/
│   │       ├── Books/
│   │       ├── Authors/
│   │       └── Reviews/
│   │
│   ├── LibrarySystem.Domain/           ← الكيانات + Interfaces فقط (لا dependencies)
│   │   ├── Entities/
│   │   │   ├── User.cs
│   │   │   ├── Book.cs
│   │   │   ├── Author.cs
│   │   │   ├── Category.cs
│   │   │   ├── Download.cs
│   │   │   └── Review.cs
│   │   ├── Interfaces/
│   │   │   ├── Repositories/
│   │   │   │   ├── IUserRepository.cs
│   │   │   │   ├── IBookRepository.cs
│   │   │   │   └── ...
│   │   │   └── Services/
│   │   │       ├── IAuthService.cs
│   │   │       └── ...
│   │   └── Common/
│   │       ├── Result.cs               ← Result<T> Pattern
│   │       ├── Error.cs
│   │       └── PagedResult.cs
│   │
│   ├── LibrarySystem.Infrastructure/   ← التنفيذ الفعلي (SQL, Files, JWT)
│   │   ├── Data/
│   │   │   ├── DbConnectionFactory.cs  ← إدارة SqlConnection
│   │   │   └── Repositories/
│   │   │       ├── UserRepository.cs
│   │   │       ├── BookRepository.cs
│   │   │       ├── AuthorRepository.cs
│   │   │       ├── CategoryRepository.cs
│   │   │       └── ReviewRepository.cs
│   │   ├── Auth/
│   │   │   ├── PasswordHasher.cs       ← PBKDF2 من الصفر
│   │   │   ├── JwtProvider.cs          ← بناء JWT يدوياً
│   │   │   └── JwtValidator.cs         ← التحقق من JWT يدوياً
│   │   └── Storage/
│   │       └── FileStorageService.cs   ← رفع وتحميل الملفات
│   │
│   └── LibrarySystem.Shared/           ← أدوات مشتركة بين جميع الطبقات
│       ├── Constants/
│       │   ├── Roles.cs
│       │   └── ErrorCodes.cs
│       └── Helpers/
│           ├── DateHelper.cs
│           └── StringHelper.cs
│
├── database/
│   ├── schema.sql                      ← إنشاء جميع الجداول
│   ├── seed.sql                        ← بيانات تجريبية
│   └── migrations/                     ← تغييرات قاعدة البيانات مرتبة
│       ├── 001_initial.sql
│       └── 002_add_indexes.sql
│
├── docs/
│   ├── architecture.md                 ← شرح القرارات المعمارية
│   ├── auth-flow.md                    ← شرح كامل لتدفق المصادقة
│   ├── routing.md                      ← كيف يعمل الـ Router
│   └── di-container.md                ← كيف يعمل الـ IoC Container
│
├── postman/
│   └── LibrarySystem.postman_collection.json
│
└── README.md
```

---

## 🗄️ قاعدة البيانات — SQL Server

### مخطط الجداول (ERD)

```
Users ──────────── Downloads ──────── Books ──────── Authors
  │                                      │
  └──────────── Reviews ─────────────────┘
                                         │
                                    Categories
```

### تفاصيل الجداول

```sql
-- ========================================
-- USERS
-- ========================================
CREATE TABLE Users (
    Id            INT           PRIMARY KEY IDENTITY(1,1),
    Username      NVARCHAR(50)  NOT NULL UNIQUE,
    Email         NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash  NVARCHAR(256) NOT NULL,   -- PBKDF2 Hash
    PasswordSalt  NVARCHAR(256) NOT NULL,   -- Random Salt
    Role          NVARCHAR(20)  NOT NULL DEFAULT 'User',  -- 'Admin' | 'User'
    RefreshToken      NVARCHAR(256) NULL,
    RefreshTokenExpiry DATETIME2    NULL,
    IsActive      BIT           NOT NULL DEFAULT 1,
    CreatedAt     DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

-- ========================================
-- AUTHORS
-- ========================================
CREATE TABLE Authors (
    Id          INT           PRIMARY KEY IDENTITY(1,1),
    Name        NVARCHAR(100) NOT NULL,
    Bio         NVARCHAR(1000) NULL,
    Nationality NVARCHAR(50)  NULL,
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

-- ========================================
-- CATEGORIES
-- ========================================
CREATE TABLE Categories (
    Id          INT           PRIMARY KEY IDENTITY(1,1),
    Name        NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(500) NULL
);

-- ========================================
-- BOOKS
-- ========================================
CREATE TABLE Books (
    Id            INT           PRIMARY KEY IDENTITY(1,1),
    Title         NVARCHAR(200) NOT NULL,
    AuthorId      INT           NOT NULL REFERENCES Authors(Id),
    CategoryId    INT           NOT NULL REFERENCES Categories(Id),
    ISBN          NVARCHAR(20)  NULL UNIQUE,
    Description   NVARCHAR(2000) NULL,
    CoverImagePath NVARCHAR(500) NULL,   -- مسار صورة الغلاف
    FilePath      NVARCHAR(500) NOT NULL, -- مسار ملف PDF
    FileSize      BIGINT        NOT NULL, -- بالـ Bytes
    Language      NVARCHAR(30)  NOT NULL DEFAULT 'Arabic',
    PublishedYear INT           NULL,
    DownloadCount INT           NOT NULL DEFAULT 0,
    IsActive      BIT           NOT NULL DEFAULT 1,
    CreatedAt     DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

-- ========================================
-- DOWNLOADS
-- ========================================
CREATE TABLE Downloads (
    Id           INT       PRIMARY KEY IDENTITY(1,1),
    UserId       INT       NOT NULL REFERENCES Users(Id),
    BookId       INT       NOT NULL REFERENCES Books(Id),
    DownloadedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    IPAddress    NVARCHAR(45) NULL
);

-- ========================================
-- REVIEWS
-- ========================================
CREATE TABLE Reviews (
    Id         INT           PRIMARY KEY IDENTITY(1,1),
    UserId     INT           NOT NULL REFERENCES Users(Id),
    BookId     INT           NOT NULL REFERENCES Books(Id),
    Rating     TINYINT       NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comment    NVARCHAR(1000) NULL,
    IsApproved BIT           NOT NULL DEFAULT 0,
    CreatedAt  DATETIME2     NOT NULL DEFAULT GETUTCDATE(),
    UNIQUE (UserId, BookId)   -- مستخدم واحد = تقييم واحد لكل كتاب
);

-- ========================================
-- INDEXES للأداء
-- ========================================
CREATE INDEX IX_Books_AuthorId    ON Books(AuthorId);
CREATE INDEX IX_Books_CategoryId  ON Books(CategoryId);
CREATE INDEX IX_Downloads_UserId  ON Downloads(UserId);
CREATE INDEX IX_Downloads_BookId  ON Downloads(BookId);
CREATE INDEX IX_Reviews_BookId    ON Reviews(BookId);
```

---

## 🔐 نظام المصادقة — من الصفر

### تدفق التسجيل (Register)

```
Client
  │
  ├─► POST /api/auth/register  { username, email, password }
  │
  │   [1] Validate input manually (بدون FluentValidation)
  │   [2] Check email uniqueness (Raw SQL)
  │   [3] Generate random Salt (32 bytes)
  │   [4] Hash password: PBKDF2(password + salt, iterations: 100_000)
  │   [5] Save to DB
  │   [6] Return 201 Created
  │
  └◄─ { message: "Account created successfully" }
```

### تدفق تسجيل الدخول (Login)

```
Client
  │
  ├─► POST /api/auth/login  { email, password }
  │
  │   [1] Find user by email (Raw SQL)
  │   [2] Retrieve stored Salt
  │   [3] Hash(password + salt) ثم مقارنة بالـ Hash المخزون
  │   [4] Generate JWT (Header.Payload.Signature) يدوياً
  │   [5] Generate Refresh Token (random GUID)
  │   [6] Save Refresh Token in DB
  │
  └◄─ { accessToken, refreshToken, expiresIn }
```

### بنية JWT يدوياً

```
Header:  { "alg": "HS256", "typ": "JWT" }
Payload: { "sub": userId, "role": "User", "exp": unixTimestamp }
Signature: HMACSHA256(base64(header) + "." + base64(payload), secretKey)
```

> **لاحظ:** لن نستخدم `System.IdentityModel.Tokens.Jwt` — سنبني Base64Url + HMAC بأنفسنا.

---

## 🛣️ نظام الـ Routing — يدوياً

بدلاً من `[HttpGet]` و`[Route]` التقليديين، سنبني Router بسيطاً:

```csharp
// كيف يعمل Router يدوي
public class Router
{
    private readonly List<Route> _routes = new();

    public void Get(string path, Func<HttpContext, Task> handler)
        => _routes.Add(new Route("GET", path, handler));

    public void Post(string path, Func<HttpContext, Task> handler)
        => _routes.Add(new Route("POST", path, handler));

    public async Task RouteAsync(HttpContext context)
    {
        var route = _routes.FirstOrDefault(r =>
            r.Method == context.Request.Method &&
            Matches(r.Pattern, context.Request.Path));

        if (route is null)
        {
            context.Response.StatusCode = 404;
            return;
        }

        await route.Handler(context);
    }
}
```

---

## 💉 نظام الـ Dependency Injection — يدوياً

```csharp
// IoC Container بسيط
public class Container
{
    private readonly Dictionary<Type, Func<object>> _registrations = new();

    public void Register<TInterface, TImplementation>()
        where TImplementation : TInterface
    {
        _registrations[typeof(TInterface)] =
            () => CreateInstance(typeof(TImplementation));
    }

    public T Resolve<T>() => (T)Resolve(typeof(T));

    private object Resolve(Type type)
    {
        if (_registrations.TryGetValue(type, out var factory))
            return factory();

        // Auto-resolve via reflection (كيف تعمل Microsoft DI)
        return CreateInstance(type);
    }

    private object CreateInstance(Type type)
    {
        var constructor = type.GetConstructors().First();
        var parameters = constructor.GetParameters()
            .Select(p => Resolve(p.ParameterType))
            .ToArray();
        return Activator.CreateInstance(type, parameters)!;
    }
}
```

---

## ✅ نظام الـ Validation — يدوياً

```csharp
// بدلاً من FluentValidation
public abstract class Validator<T>
{
    private readonly List<ValidationError> _errors = new();

    protected void RuleFor(string field, string value, Action<RuleBuilder> rules)
        => rules(new RuleBuilder(field, value, _errors));

    public ValidationResult Validate(T model)
    {
        ValidateModel(model);
        return new ValidationResult(_errors);
    }

    protected abstract void ValidateModel(T model);
}

// الاستخدام
public class RegisterValidator : Validator<RegisterDto>
{
    protected override void ValidateModel(RegisterDto dto)
    {
        RuleFor("Email", dto.Email, r => r
            .NotEmpty()
            .IsEmail()
            .MaxLength(100));

        RuleFor("Password", dto.Password, r => r
            .NotEmpty()
            .MinLength(8)
            .HasUppercase()
            .HasNumber());
    }
}
```

---

## 🎯 Result Pattern — بدلاً من Exceptions

```csharp
// بدلاً من throw new Exception()
public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public Error? Error { get; }

    private Result(T value) => (IsSuccess, Value) = (true, value);
    private Result(Error error) => (IsSuccess, Error) = (false, error);

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(Error error) => new(error);
}

public record Error(string Code, string Message);

// الاستخدام في Service
public async Task<Result<BookDto>> GetBookByIdAsync(int id)
{
    var book = await _bookRepository.GetByIdAsync(id);

    if (book is null)
        return Result<BookDto>.Failure(new Error("BOOK_NOT_FOUND", "الكتاب غير موجود"));

    return Result<BookDto>.Success(book.ToDto());
}
```

---

## 📡 API Endpoints

### Auth
| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| POST | `/api/auth/register` | تسجيل مستخدم جديد | ❌ |
| POST | `/api/auth/login` | تسجيل الدخول | ❌ |
| POST | `/api/auth/refresh` | تجديد الـ Token | ❌ |
| POST | `/api/auth/logout` | تسجيل الخروج | ✅ |

### Books
| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| GET | `/api/books` | قائمة الكتب (مع Pagination) | ❌ |
| GET | `/api/books/{id}` | تفاصيل كتاب | ❌ |
| GET | `/api/books/{id}/download` | تحميل الكتاب | ✅ User |
| POST | `/api/books` | إضافة كتاب | ✅ Admin |
| PUT | `/api/books/{id}` | تعديل كتاب | ✅ Admin |
| DELETE | `/api/books/{id}` | حذف كتاب | ✅ Admin |

### Authors
| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| GET | `/api/authors` | قائمة المؤلفين | ❌ |
| GET | `/api/authors/{id}` | تفاصيل مؤلف + كتبه | ❌ |
| POST | `/api/authors` | إضافة مؤلف | ✅ Admin |
| PUT | `/api/authors/{id}` | تعديل مؤلف | ✅ Admin |

### Categories
| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| GET | `/api/categories` | قائمة التصنيفات | ❌ |
| POST | `/api/categories` | إضافة تصنيف | ✅ Admin |

### Reviews
| Method | Endpoint | Description | Auth |
|--------|----------|-------------|------|
| GET | `/api/books/{id}/reviews` | تقييمات كتاب | ❌ |
| POST | `/api/books/{id}/reviews` | إضافة تقييم | ✅ User |
| DELETE | `/api/reviews/{id}` | حذف تقييم | ✅ Admin |

---

## 🚦 معالجة الأخطاء — الاستجابة الموحدة

جميع ردود الـ API تتبع هذا الشكل:

```json
// ✅ نجاح
{
  "success": true,
  "data": { ... },
  "message": null
}

// ❌ خطأ
{
  "success": false,
  "data": null,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "بيانات غير صحيحة",
    "details": [
      { "field": "Email", "message": "البريد الإلكتروني غير صحيح" },
      { "field": "Password", "message": "كلمة المرور قصيرة جداً" }
    ]
  }
}
```

---

## 🗺️ خطة التطوير (Roadmap)

```
Phase 1 — الأساس ✦
  ☐ إنشاء المشروع وهيكل المجلدات
  ☐ Domain Layer: Entities + Interfaces + Result Pattern
  ☐ Database: Schema SQL + Seed Data
  ☐ DbConnectionFactory (Raw SqlClient)

Phase 2 — البنية التحتية ✦
  ☐ IoC Container يدوي
  ☐ Manual Router + Middleware Pipeline
  ☐ Error Handling Middleware
  ☐ Logging Middleware

Phase 3 — المصادقة ✦
  ☐ Password Hasher (PBKDF2 بدون مكتبات)
  ☐ JWT Builder يدوياً (بدون System.IdentityModel)
  ☐ JWT Validator يدوياً
  ☐ Refresh Token Logic
  ☐ Auth Middleware (Role-based)

Phase 4 — Repositories ✦
  ☐ UserRepository (Raw SQL)
  ☐ BookRepository + Pagination
  ☐ AuthorRepository
  ☐ CategoryRepository
  ☐ ReviewRepository
  ☐ DownloadRepository

Phase 5 — Application Layer ✦
  ☐ Validation Engine
  ☐ Manual Mapper (Extension Methods)
  ☐ Services (Auth, Book, Author, Category, Review)

Phase 6 — API Endpoints ✦
  ☐ Auth Endpoints
  ☐ Books Endpoints + File Upload/Download
  ☐ Authors Endpoints
  ☐ Categories Endpoints
  ☐ Reviews Endpoints

Phase 7 — التوثيق ✦
  ☐ Postman Collection
  ☐ Architecture Docs
  ☐ README النهائي
```

---

## 🧠 المفاهيم التي ستتعلمها

| المفهوم | أين نطبقه |
|---------|----------|
| **HTTP Pipeline** | AppBuilder + Middleware chain |
| **Routing** | Router.cs — مطابقة URL يدوياً |
| **Dependency Injection** | Container.cs — Reflection + Activator |
| **Password Security** | PBKDF2 + Salt + Timing-safe compare |
| **JWT Structure** | Base64Url + HMAC-SHA256 يدوياً |
| **Repository Pattern** | فصل SQL عن منطق الأعمال |
| **Result Pattern** | بديل Exceptions للأخطاء المتوقعة |
| **Validation** | Pipeline يدوي بدون FluentValidation |
| **Object Mapping** | Extension Methods بدون AutoMapper |
| **File Handling** | Stream-based upload/download |
| **SQL Injection Prevention** | Parameterized Queries |
| **Pagination** | OFFSET/FETCH في SQL مباشرة |

---

## ⚙️ متطلبات التشغيل

- .NET 8 SDK
- SQL Server 2019+ (أو SQL Server Express مجاناً)
- أي IDE: Visual Studio / Rider / VS Code

---

## 🚀 التشغيل

```bash
# 1. استنساخ المشروع
git clone https://github.com/YOUR_USERNAME/library-system-under-the-hood.git
cd library-system-from-scratch

# 2. إعداد قاعدة البيانات
# افتح SQL Server Management Studio وشغّل:
# database/schema.sql
# database/seed.sql

# 3. إعداد الـ Connection String في appsettings.json
{
  "ConnectionStrings": {
    "Default": "Server=localhost;Database=LibrarySystem;Trusted_Connection=true;"
  },
  "Jwt": {
    "SecretKey": "YOUR_SECRET_KEY_MIN_32_CHARS",
    "ExpiryMinutes": 60
  }
}

# 4. تشغيل المشروع
cd src/LibrarySystem.API
dotnet run
```

---

## 📖 التوثيق التفصيلي

| الملف | المحتوى |
|-------|---------|
| [docs/architecture.md](docs/architecture.md) | لماذا اخترنا هذه المعمارية |
| [docs/auth-flow.md](docs/auth-flow.md) | شرح كامل لـ JWT و Password Hashing |
| [docs/routing.md](docs/routing.md) | كيف بنينا الـ Router |
| [docs/di-container.md](docs/di-container.md) | كيف يعمل الـ IoC Container |

---

## 🤝 المساهمة

هذا المشروع تعليمي مفتوح المصدر. إذا وجدت خطأ أو لديك اقتراح:
1. افتح Issue
2. أو أرسل Pull Request مع شرح التغيير

---

## 📄 الترخيص

MIT License — يمكنك استخدام هذا الكود للتعلم والتعليم بحرية.

---

<div align="center">

**صُنع بهدف التعلم العميق، لا الاختصار**

⭐ إذا أفادك المشروع، لا تنسَ النجمة

</div>
