-- ============================================================
-- Seed Data — بيانات تجريبية
-- ============================================================
USE LibrarySystem;
GO

-- ── Categories ───────────────────────────────────────────────
INSERT INTO Categories (Name, Description) VALUES
    (N'برمجة وتقنية',  N'كتب البرمجة وعلوم الحاسب'),
    (N'روايات عربية',  N'الروايات والقصص العربية'),
    (N'تطوير الذات',   N'كتب تطوير الذات والإنتاجية'),
    (N'تاريخ',         N'الكتب التاريخية'),
    (N'علوم',          N'الكتب العلمية والأكاديمية');

-- ── Authors ──────────────────────────────────────────────────
INSERT INTO Authors (Name, Bio, Nationality) VALUES
    (N'روبرت مارتن',     N'مهندس برمجيات أمريكي مشهور بكتاب Clean Code', N'أمريكي'),
    (N'نجيب محفوظ',      N'أديب مصري حائز على جائزة نوبل في الأدب',      N'مصري'),
    (N'ستيفن هوكينج',    N'عالم فيزياء نظرية بريطاني شهير',               N'بريطاني'),
    (N'طه حسين',         N'أديب وناقد أدبي مصري بارز',                    N'مصري');

-- ── Admin User ───────────────────────────────────────────────
-- Password: Admin@123456
-- Hash generated with PBKDF2 SHA256, 100000 iterations
INSERT INTO Users (Username, Email, PasswordHash, PasswordSalt, Role) VALUES
    (N'admin',
     N'admin@library.com',
     N'PLACEHOLDER_HASH',
     N'PLACEHOLDER_SALT',
     N'Admin');

-- ملاحظة: قم بتوليد الـ Hash الحقيقي عبر تشغيل التطبيق
-- أو استخدم endpoint التسجيل: POST /api/auth/register

GO
