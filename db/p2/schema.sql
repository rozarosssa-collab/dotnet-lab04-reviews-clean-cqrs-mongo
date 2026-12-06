-- Проєкт №2: каталог (SQL Server, доступ через EF Core).
-- Схему створює EF Core міграціями (Services/Catalog/Catalog.Dal/Migrations); цей скрипт —
-- еквівалент для ручного розгортання. Згенерований міграцією ідемпотентний скрипт лежить
-- поруч: migration-InitialCreate.sql.
--
-- Лаб. 03: Description переїхав із Products до нової таблиці ProductDetails (зв'язок 1:1),
-- а CHECK на ціну став строгим (Price > 0), як вимагає правило сутності Product.

IF OBJECT_ID('dbo.ProductTags', 'U')    IS NOT NULL DROP TABLE dbo.ProductTags;
IF OBJECT_ID('dbo.ProductDetails', 'U') IS NOT NULL DROP TABLE dbo.ProductDetails;
IF OBJECT_ID('dbo.Products', 'U')       IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID('dbo.Tags', 'U')           IS NOT NULL DROP TABLE dbo.Tags;
IF OBJECT_ID('dbo.Categories', 'U')     IS NOT NULL DROP TABLE dbo.Categories;
GO

CREATE TABLE dbo.Categories
(
    Id   INT IDENTITY(1,1) CONSTRAINT PK_Categories PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE
);
GO

-- 1:N — товарів у категорії багато
CREATE TABLE dbo.Products
(
    Id            INT IDENTITY(1,1) CONSTRAINT PK_Products PRIMARY KEY,
    Sku           NVARCHAR(32)  NOT NULL CONSTRAINT UQ_Products_Sku UNIQUE,
    Name          NVARCHAR(200) NOT NULL,
    Price         DECIMAL(18,2) NOT NULL,
    RoastLevel    NVARCHAR(20)  NOT NULL CONSTRAINT DF_Products_Roast DEFAULT (''),
    StockQuantity INT           NOT NULL CONSTRAINT DF_Products_Stock DEFAULT (0),
    CategoryId    INT           NOT NULL,
    IsDeleted     BIT           NOT NULL CONSTRAINT DF_Products_IsDeleted DEFAULT (0),
    CreatedAt     DATETIME2(3)  NOT NULL CONSTRAINT DF_Products_Created DEFAULT (SYSUTCDATETIME()),
    UpdatedAt     DATETIME2(3)  NULL,
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(Id),
    CONSTRAINT CK_Products_Price CHECK (Price > 0),
    CONSTRAINT CK_Products_Stock CHECK (StockQuantity >= 0),
    CONSTRAINT CK_Products_Roast CHECK (RoastLevel IN ('', 'light', 'medium', 'dark'))
);
GO

-- 1:1 — ключ ProductId одночасно первинний і зовнішній
CREATE TABLE dbo.ProductDetails
(
    ProductId    INT           NOT NULL CONSTRAINT PK_ProductDetails PRIMARY KEY,
    Description  NVARCHAR(MAX) NULL,
    Manufacturer NVARCHAR(100) NULL,
    CONSTRAINT FK_ProductDetails_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
);
GO

CREATE TABLE dbo.Tags
(
    Id   INT IDENTITY(1,1) CONSTRAINT PK_Tags PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL CONSTRAINT UQ_Tags_Name UNIQUE
);
GO

-- M:N з власним полем: дата додавання мітки
CREATE TABLE dbo.ProductTags
(
    ProductId INT          NOT NULL,
    TagId     INT          NOT NULL,
    AddedAt   DATETIME2(3) NOT NULL CONSTRAINT DF_ProductTags_Added DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_ProductTags PRIMARY KEY (ProductId, TagId),
    CONSTRAINT FK_ProductTags_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE,
    CONSTRAINT FK_ProductTags_Tags     FOREIGN KEY (TagId)     REFERENCES dbo.Tags(Id)     ON DELETE CASCADE
);
GO

-- індекс під найчастіший запит: список товарів категорії
CREATE INDEX IX_Products_Category ON dbo.Products (CategoryId, IsDeleted) INCLUDE (Name, Price);
CREATE INDEX IX_Products_Name ON dbo.Products (Name);
CREATE INDEX IX_ProductTags_TagId ON dbo.ProductTags (TagId);
GO
