-- ============================================================
-- LibrarySystem Database Schema
-- SQL Server 2019+
-- ============================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'LibrarySystem')
    CREATE DATABASE LibrarySystem;
GO

USE LibrarySystem;
GO

-- ── Users ────────────────────────────────────────────────────
CREATE TABLE Users (
    Id                  INT           PRIMARY KEY IDENTITY(1,1),
    Username            NVARCHAR(50)  NOT NULL UNIQUE,
    Email               NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash        NVARCHAR(512) NOT NULL,
    PasswordSalt        NVARCHAR(512) NOT NULL,
    Role                NVARCHAR(20)  NOT NULL DEFAULT 'User'
                            CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin','User')),
    RefreshToken        NVARCHAR(512) NULL,
    RefreshTokenExpiry  DATETIME2     NULL,
    IsActive            BIT           NOT NULL DEFAULT 1,
    CreatedAt           DATETIME2     NOT NULL DEFAULT GETUTCDATE()
);

-- ── Authors ──────────────────────────────────────────────────
CREATE TABLE Authors (
    Id          INT            PRIMARY KEY IDENTITY(1,1),
    Name        NVARCHAR(100)  NOT NULL,
    Bio         NVARCHAR(1000) NULL,
    Nationality NVARCHAR(50)   NULL,
    CreatedAt   DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);

-- ── Categories ───────────────────────────────────────────────
CREATE TABLE Categories (
    Id          INT           PRIMARY KEY IDENTITY(1,1),
    Name        NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(500) NULL
);

-- ── Books ────────────────────────────────────────────────────
CREATE TABLE Books (
    Id             INT            PRIMARY KEY IDENTITY(1,1),
    Title          NVARCHAR(200)  NOT NULL,
    AuthorId       INT            NOT NULL REFERENCES Authors(Id),
    CategoryId     INT            NOT NULL REFERENCES Categories(Id),
    ISBN           NVARCHAR(20)   NULL UNIQUE,
    Description    NVARCHAR(2000) NULL,
    CoverImagePath NVARCHAR(500)  NULL,
    FilePath       NVARCHAR(500)  NOT NULL,
    FileSize       BIGINT         NOT NULL,
    Language       NVARCHAR(30)   NOT NULL DEFAULT 'Arabic',
    PublishedYear  INT            NULL,
    DownloadCount  INT            NOT NULL DEFAULT 0,
    IsActive       BIT            NOT NULL DEFAULT 1,
    CreatedAt      DATETIME2      NOT NULL DEFAULT GETUTCDATE()
);

-- ── Downloads ────────────────────────────────────────────────
CREATE TABLE Downloads (
    Id           INT          PRIMARY KEY IDENTITY(1,1),
    UserId       INT          NOT NULL REFERENCES Users(Id),
    BookId       INT          NOT NULL REFERENCES Books(Id),
    DownloadedAt DATETIME2    NOT NULL DEFAULT GETUTCDATE(),
    IPAddress    NVARCHAR(45) NULL
);

-- ── Reviews ──────────────────────────────────────────────────
CREATE TABLE Reviews (
    Id         INT            PRIMARY KEY IDENTITY(1,1),
    UserId     INT            NOT NULL REFERENCES Users(Id),
    BookId     INT            NOT NULL REFERENCES Books(Id),
    Rating     TINYINT        NOT NULL CONSTRAINT CK_Reviews_Rating CHECK (Rating BETWEEN 1 AND 5),
    Comment    NVARCHAR(1000) NULL,
    IsApproved BIT            NOT NULL DEFAULT 0,
    CreatedAt  DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT UQ_Reviews_UserBook UNIQUE (UserId, BookId)
);

-- ── Indexes ──────────────────────────────────────────────────
CREATE INDEX IX_Books_AuthorId    ON Books(AuthorId);
CREATE INDEX IX_Books_CategoryId  ON Books(CategoryId);
CREATE INDEX IX_Books_IsActive    ON Books(IsActive);
CREATE INDEX IX_Downloads_UserId  ON Downloads(UserId);
CREATE INDEX IX_Downloads_BookId  ON Downloads(BookId);
CREATE INDEX IX_Reviews_BookId    ON Reviews(BookId);
CREATE INDEX IX_Reviews_UserId    ON Reviews(UserId);
GO
