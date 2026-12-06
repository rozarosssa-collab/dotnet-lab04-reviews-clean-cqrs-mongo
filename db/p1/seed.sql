-- Ідемпотентний сід: перед вставкою перевіряється наявність

-- Знімки товарів (ідентифікатори збігаються з каталогом з Проєкту №2)
IF NOT EXISTS (SELECT 1 FROM dbo.ProductSnapshots WHERE Id = 1)
    INSERT INTO dbo.ProductSnapshots (Id, Name, Price) VALUES (1, N'Еспресо-машина', 7499.00);

IF NOT EXISTS (SELECT 1 FROM dbo.ProductSnapshots WHERE Id = 2)
    INSERT INTO dbo.ProductSnapshots (Id, Name, Price) VALUES (2, N'Кавові зерна, 1 кг', 549.50);

IF NOT EXISTS (SELECT 1 FROM dbo.ProductSnapshots WHERE Id = 3)
    INSERT INTO dbo.ProductSnapshots (Id, Name, Price) VALUES (3, N'Паперові фільтри V60 (100 шт.)', 189.00);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Promotions WHERE Code = 'WELCOME10')
    INSERT INTO dbo.Promotions (Code, Percent_) VALUES ('WELCOME10', 10);

IF NOT EXISTS (SELECT 1 FROM dbo.Promotions WHERE Code = 'BLACKFRIDAY')
    INSERT INTO dbo.Promotions (Code, Percent_) VALUES ('BLACKFRIDAY', 30);
GO

DECLARE @Customer UNIQUEIDENTIFIER = '11111111-1111-1111-1111-111111111111';

IF NOT EXISTS (SELECT 1 FROM dbo.Orders WHERE CustomerId = @Customer)
BEGIN
    DECLARE @Items dbo.OrderItemType;

    INSERT INTO @Items (ProductId, ProductName, Quantity, UnitPrice)
    VALUES (1, N'Еспресо-машина', 1, 7499.00),
           (2, N'Кавові зерна, 1 кг', 2, 549.50);

    EXEC dbo.usp_CreateOrder @CustomerId = @Customer, @Items = @Items;
END
GO
