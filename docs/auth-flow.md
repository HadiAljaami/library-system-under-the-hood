# Auth Flow — شرح مفصّل

## 1. Password Hashing (PasswordHasher.cs)

### لماذا لا نخزّن كلمة المرور مباشرة؟
لو اخترقت قاعدة البيانات، يحصل المخترق على كلمات مرور الجميع.

### لماذا لا نستخدم MD5/SHA256 مباشرة؟
هذه الـ Functions سريعة جداً → يمكن تجربة مليارات الكلمات في الثانية (Brute Force).

### الحل: PBKDF2 + Salt

```
password = "Admin@123"
salt     = RandomBytes(32)   ← عشوائي لكل مستخدم
hash     = PBKDF2(password + salt, iterations=100_000)
```

- **Salt**: يجعل نفس الـ password ينتج hashes مختلفة لكل مستخدم → يمنع Rainbow Tables
- **100,000 iterations**: يجعل كل محاولة تأخذ ~100ms → يمنع Brute Force
- **FixedTimeEquals**: مقارنة ثابتة الوقت → تمنع Timing Attack

---

## 2. JWT Structure (JwtProvider.cs)

### بنية الـ Token
```
eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9   ← Header (Base64Url)
.
eyJzdWIiOiIxIiwicm9sZSI6IlVzZXIiLCJleHAiOjE3MDAwMDAwMDB9   ← Payload
.
SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c   ← Signature
```

### Header
```json
{ "alg": "HS256", "typ": "JWT" }
```

### Payload (Claims)
```json
{
  "sub":   "42",          ← User ID
  "email": "a@b.com",
  "role":  "User",
  "iat":   1700000000,    ← Issued At (Unix timestamp)
  "exp":   1700003600     ← Expires At (iat + 60 min)
}
```

### Signature
```
HMACSHA256(
  base64url(header) + "." + base64url(payload),
  secretKey
)
```

الـ Signature تضمن أن الـ Token لم يُعدَّل — لأن فقط السيرفر يملك الـ secretKey.

### لماذا Base64Url وليس Base64 العادي؟
```
Base64:    +  /  =
Base64Url: -  _  (بدون padding)
```
لأن `+` و`/` و`=` لها معنى خاص في الـ URL.

---

## 3. Refresh Token Strategy

### المشكلة
- Access Token صالح لساعة واحدة فقط (أمان)
- لكن المستخدم لا يريد تسجيل دخول كل ساعة (تجربة مستخدم)

### الحل: Refresh Token
```
Access Token:  قصير العمر (60 دقيقة) ← يُرسَل في كل request
Refresh Token: طويل العمر (7 أيام)   ← يُستخدم فقط لتجديد Access Token
               مخزون في DB (يمكن إلغاؤه)
```

### تدفق التجديد
```
1. Access Token انتهى
2. Client يرسل: POST /api/auth/refresh { refreshToken: "..." }
3. Server يتحقق من الـ refreshToken في DB
4. Server يُولّد Access Token جديد + Refresh Token جديد
5. يُحدّث DB ويُرجع التوكنَيْن
```

---

## 4. Auth Middleware

```csharp
// كيف يعمل
var authHeader = ctx.Request.Headers.Authorization; // "Bearer eyJ..."
var token = authHeader["Bearer ".Length..];          // "eyJ..."
var (isValid, userId, role) = _jwt.ValidateAccessToken(token);

if (isValid)
    ctx.User = new ClaimsPrincipal(new ClaimsIdentity([
        new Claim("sub",  userId.ToString()),
        new Claim("role", role)
    ]));
```

### لماذا لا يرفض الـ Middleware الـ Request مباشرة؟
لأن بعض الـ Endpoints لا تحتاج Auth (مثل GET /api/books).
الـ Middleware يُعبّئ فقط — كل Endpoint يقرر إذا يحتاج Auth أم لا.
