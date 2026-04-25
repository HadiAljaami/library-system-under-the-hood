# Manual Routing — شرح مفصّل

## كيف يعمل الـ Router يدوياً

### 1. التسجيل (Registration)
```csharp
router.Get("/api/books",      handler1);  // GET /api/books
router.Get("/api/books/{id}", handler2);  // GET /api/books/42
router.Post("/api/books",     handler3);  // POST /api/books
```

### 2. المطابقة (Matching)
```
Request: GET /api/books/42

للكل Route مسجّل:
  Route 1: GET /api/books      → هل /api/books/42 يطابق /api/books؟       ❌
  Route 2: GET /api/books/{id} → هل /api/books/42 يطابق /api/books/{id}?  ✅
    → id = "42"
    → استدعِ handler2(ctx, { id: "42" })
```

### 3. استخراج Route Parameters
```
Pattern: /api/books/{id}/reviews
URL:     /api/books/42/reviews

Regex:   ^/api/books/(?<id>[^/]+)/reviews$
Match:   id = "42"
```

---

## مقارنة: Router يدوي vs ASP.NET Routing

| | Router يدوي | ASP.NET Routing |
|--|--|--|
| الكود | ~80 سطر | آلاف الأسطر |
| الميزات | أساسية | متقدمة جداً |
| الأداء | جيد | أفضل (trie-based) |
| الفهم | شفاف 100% | مخفي في الـ framework |

ASP.NET يستخدم **Route Trees** (Trie structure) لمطابقة أسرع من O(n) إلى O(log n).
نحن نستخدم Linear Search بسيطة — كافية لأغراض التعلم.

---

## Middleware Pipeline

```
Request → [E] → [L] → [A] → [Router] → Response
          ↑      ↑      ↑
          │      │      └── Auth Middleware: يُعبّئ ctx.User
          │      └───────── Logging Middleware: يسجّل الطلب  
          └──────────────── Error Middleware: يلتقط الأخطاء
```

كل Middleware يستقبل `RequestDelegate next` ويستدعيه للانتقال للتالي:
```csharp
public async Task InvokeAsync(HttpContext ctx)
{
    // كود قبل
    await _next(ctx);  // ← انتقل للـ Middleware التالي
    // كود بعد
}
```

هذا هو نفس مبدأ **Chain of Responsibility** pattern.
