# Architecture Decisions

## لماذا Layered Architecture؟

اخترنا Layered Architecture البسيطة بدلاً من Clean/Hexagonal لأسباب تعليمية:
- الفصل واضح بدون تعقيد زائد
- كل طبقة لها مسؤولية واحدة
- سهل الشرح والتعليم

## تدفق الطلب (Request Flow)

```
HTTP Request
    ↓
ErrorMiddleware      ← يلتقط كل الأخطاء
    ↓
LoggingMiddleware    ← يسجّل الطلب
    ↓
AuthMiddleware       ← يتحقق من JWT ويُعبّئ ctx.User
    ↓
Router               ← يبحث عن Handler المناسب
    ↓
Endpoint Handler     ← يقرأ الطلب، يتحقق من الصلاحيات
    ↓
Application Service  ← منطق الأعمال + Validation
    ↓
Repository           ← Raw SQL queries
    ↓
SQL Server
    ↓
HTTP Response        ← JSON موحّد { success, data, error }
```

## قرارات تصميمية مهمة

### 1. Result Pattern بدلاً من Exceptions
```csharp
// بدلاً من:
throw new NotFoundException("الكتاب غير موجود");

// نكتب:
return Result<BookDto>.Failure(new AppError("BOOK_NOT_FOUND", "الكتاب غير موجود"));
```
**السبب:** Exceptions مكلفة performatively وتُستخدم للحالات الاستثنائية فقط.
"كتاب غير موجود" ليس استثناءً — هو نتيجة متوقعة.

### 2. Manual Mapper بدلاً من AutoMapper
```csharp
// بدلاً من:
_mapper.Map<BookDto>(book);

// نكتب:
book.ToDto(baseUrl);
```
**السبب:** نرى بوضوح ما يُحوَّل. AutoMapper يخفي الـ mapping ويصعّب debugging.

### 3. Raw SQL بدلاً من EF Core
```csharp
// بدلاً من:
_context.Books.Include(b => b.Author).Where(b => b.IsActive).ToListAsync();

// نكتب:
SELECT b.*, a.Name AS AuthorName FROM Books b INNER JOIN Authors a ON b.AuthorId = a.Id WHERE b.IsActive = 1
```
**السبب:** SQL صريح، نتحكم في الـ queries، لا N+1 مخفية، أداء أفضل.

### 4. Manual DI Container
```csharp
container.Register<IBookRepository, BookRepository>();
var repo = container.Resolve<IBookRepository>(); // يُنشئ مع dependencies تلقائياً
```
**السبب:** نفهم كيف يعمل الـ Reflection-based DI.
