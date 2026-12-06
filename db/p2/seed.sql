-- Ідемпотентний сід довідкових даних (для ручного розгортання; застосунок сідить базу сам)

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'Кавомашини')
    INSERT INTO dbo.Categories (Name) VALUES (N'Кавомашини');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'Кава')
    INSERT INTO dbo.Categories (Name) VALUES (N'Кава');
GO

DECLARE @Machines INT = (SELECT Id FROM dbo.Categories WHERE Name = N'Кавомашини');
DECLARE @Coffee   INT = (SELECT Id FROM dbo.Categories WHERE Name = N'Кава');

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Sku = 'ESP-001')
BEGIN
    INSERT INTO dbo.Products (Sku, Name, Price, StockQuantity, CategoryId, RoastLevel)
    VALUES ('ESP-001', N'Еспресо-машина', 7499.00, 12, @Machines, '');
    INSERT INTO dbo.ProductDetails (ProductId, Description)
    VALUES (SCOPE_IDENTITY(), N'Напівавтоматична, 15 бар');
END

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Sku = 'BEAN-100')
BEGIN
    INSERT INTO dbo.Products (Sku, Name, Price, StockQuantity, CategoryId, RoastLevel)
    VALUES ('BEAN-100', N'Кавові зерна, 1 кг', 549.50, 150, @Coffee, 'medium');
    INSERT INTO dbo.ProductDetails (ProductId, Description)
    VALUES (SCOPE_IDENTITY(), N'Арабіка, середнє обсмаження');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Tags WHERE Name = N'новинка')
    INSERT INTO dbo.Tags (Name) VALUES (N'новинка');
GO
