-- Проєкт №1: замовлення (SQL Server, доступ через ADO.NET + Dapper)
-- Зв'язків із базами каталогу й відгуків немає: посилання на товар — звичайний стовпець ProductId.
-- Лаб. 02: додано ProductSnapshots — локальна копія лише тих полів товару (назва, ціна),
-- які потрібні сервісу замовлень для знімка в позиції. Залишок на складі тут НЕ дублюється
-- (його власник — каталог), тому в цій таблиці його немає.

IF OBJECT_ID('dbo.OrderItems', 'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID('dbo.OrderPayments', 'U') IS NOT NULL DROP TABLE dbo.OrderPayments;
IF OBJECT_ID('dbo.OrderPromotions', 'U') IS NOT NULL DROP TABLE dbo.OrderPromotions;
IF OBJECT_ID('dbo.Promotions', 'U') IS NOT NULL DROP TABLE dbo.Promotions;
IF OBJECT_ID('dbo.Orders', 'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID('dbo.ProductSnapshots', 'U') IS NOT NULL DROP TABLE dbo.ProductSnapshots;
GO

-- Id береться з каталогу, тому без IDENTITY
CREATE TABLE dbo.ProductSnapshots
(
    Id        INT           NOT NULL CONSTRAINT PK_ProductSnapshots PRIMARY KEY,
    Name      NVARCHAR(200) NOT NULL,
    Price     DECIMAL(18,2) NOT NULL,
    UpdatedAt DATETIME2(3)  NOT NULL CONSTRAINT DF_ProductSnapshots_Updated DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_ProductSnapshots_Price CHECK (Price >= 0)
);
GO

CREATE TABLE dbo.Orders
(
    Id          INT IDENTITY(1,1) CONSTRAINT PK_Orders PRIMARY KEY,
    CustomerId  UNIQUEIDENTIFIER NOT NULL,
    Status      INT              NOT NULL CONSTRAINT DF_Orders_Status DEFAULT (0),
    TotalAmount DECIMAL(18,2)    NOT NULL CONSTRAINT DF_Orders_Total  DEFAULT (0),
    CreatedAt   DATETIME2(3)     NOT NULL CONSTRAINT DF_Orders_Created DEFAULT (SYSUTCDATETIME()),
    CreatedBy   NVARCHAR(100)    NULL,
    UpdatedAt   DATETIME2(3)     NULL,
    UpdatedBy   NVARCHAR(100)    NULL,
    IsDeleted   BIT              NOT NULL CONSTRAINT DF_Orders_IsDeleted DEFAULT (0),
    RowVersion  ROWVERSION       NOT NULL,
    CONSTRAINT CK_Orders_Status  CHECK (Status BETWEEN 0 AND 4),
    CONSTRAINT CK_Orders_Total   CHECK (TotalAmount >= 0)
);
GO

-- 1:N — позиції на боці «багатьох»
CREATE TABLE dbo.OrderItems
(
    Id          INT IDENTITY(1,1) CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId     INT           NOT NULL,
    ProductId   INT           NOT NULL,          -- з бази каталогу, без FOREIGN KEY
    ProductName NVARCHAR(200) NOT NULL,          -- денормалізований знімок назви
    Quantity    INT           NOT NULL,
    UnitPrice   DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId)
        REFERENCES dbo.Orders(Id) ON DELETE CASCADE,
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_OrderItems_Price    CHECK (UnitPrice >= 0)
);
GO

-- 1:1 — оплата, FK водночас є первинним ключем
CREATE TABLE dbo.OrderPayments
(
    OrderId  INT           NOT NULL CONSTRAINT PK_OrderPayments PRIMARY KEY,
    Method   NVARCHAR(32)  NOT NULL,
    PaidAt   DATETIME2(3)  NULL,
    Amount   DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_OrderPayments_Orders FOREIGN KEY (OrderId)
        REFERENCES dbo.Orders(Id) ON DELETE CASCADE
);
GO

CREATE TABLE dbo.Promotions
(
    Id       INT IDENTITY(1,1) CONSTRAINT PK_Promotions PRIMARY KEY,
    Code     NVARCHAR(32) NOT NULL CONSTRAINT UQ_Promotions_Code UNIQUE,
    Percent_ INT          NOT NULL,
    CONSTRAINT CK_Promotions_Percent CHECK (Percent_ BETWEEN 1 AND 90)
);
GO

-- M:N — проміжна таблиця з двома зовнішніми ключами
CREATE TABLE dbo.OrderPromotions
(
    OrderId     INT          NOT NULL,
    PromotionId INT          NOT NULL,
    AppliedAt   DATETIME2(3) NOT NULL CONSTRAINT DF_OrderPromotions_Applied DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_OrderPromotions PRIMARY KEY (OrderId, PromotionId),
    CONSTRAINT FK_OrderPromotions_Orders     FOREIGN KEY (OrderId)     REFERENCES dbo.Orders(Id)     ON DELETE CASCADE,
    CONSTRAINT FK_OrderPromotions_Promotions FOREIGN KEY (PromotionId) REFERENCES dbo.Promotions(Id)
);
GO

-- індекс під список замовлень покупця, відсортований за датою
CREATE INDEX IX_Orders_Customer_CreatedAt ON dbo.Orders (CustomerId, CreatedAt DESC) WHERE IsDeleted = 0;

-- індекс під вибірку замовлень у конкретному статусі (використовує health-запит і метрика gauge)
CREATE INDEX IX_Orders_Status ON dbo.Orders (Status) WHERE IsDeleted = 0;

-- індекс під завантаження позицій замовлення
CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems (OrderId);
GO
