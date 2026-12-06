-- Процедури Проєкту №1.
-- Лаб. 02: процедури можуть викликатися як окремо, так і всередині транзакції Unit of Work.
-- Тому власну транзакцію вони відкривають лише коли зовнішньої немає (@@TRANCOUNT = 0),
-- а помилки повертають через THROW без SET XACT_ABORT ON — інакше SQL Server сам відкотив би
-- зовнішню транзакцію, і SqlTransaction на боці застосунку став би непридатним.
--
-- Номери помилок:
--   50001  замовлення без позицій           -> ValidationException
--   50002  замовлення не знайдено           -> NotFoundException
--   50003  недопустимий перехід статусу     -> BusinessConflictException

IF OBJECT_ID('dbo.usp_CreateOrder', 'P')         IS NOT NULL DROP PROCEDURE dbo.usp_CreateOrder;
IF OBJECT_ID('dbo.usp_ChangeOrderStatus', 'P')   IS NOT NULL DROP PROCEDURE dbo.usp_ChangeOrderStatus;
IF OBJECT_ID('dbo.usp_GetOrdersByCustomer', 'P') IS NOT NULL DROP PROCEDURE dbo.usp_GetOrdersByCustomer;
IF OBJECT_ID('dbo.usp_SoftDeleteOrder', 'P')     IS NOT NULL DROP PROCEDURE dbo.usp_SoftDeleteOrder;
GO

-- Табличний тип для передавання позицій одним параметром
IF TYPE_ID('dbo.OrderItemType') IS NOT NULL DROP TYPE dbo.OrderItemType;
GO

CREATE TYPE dbo.OrderItemType AS TABLE
(
    ProductId   INT           NOT NULL,
    ProductName NVARCHAR(200) NOT NULL,
    Quantity    INT           NOT NULL,
    UnitPrice   DECIMAL(18,2) NOT NULL
);
GO

-- Створює замовлення разом з позиціями однією атомарною операцією
CREATE PROCEDURE dbo.usp_CreateOrder
    @CustomerId UNIQUEIDENTIFIER,
    @Items      dbo.OrderItemType READONLY
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM @Items)
        THROW 50001, 'Order must contain at least one item', 1;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRANSACTION;

        DECLARE @Total DECIMAL(18,2) = (SELECT SUM(Quantity * UnitPrice) FROM @Items);

        INSERT INTO dbo.Orders (CustomerId, Status, TotalAmount)
        VALUES (@CustomerId, 0, @Total);

        DECLARE @OrderId INT = SCOPE_IDENTITY();

        INSERT INTO dbo.OrderItems (OrderId, ProductId, ProductName, Quantity, UnitPrice)
        SELECT @OrderId, ProductId, ProductName, Quantity, UnitPrice FROM @Items;

        IF @OwnTran = 1 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH

    SELECT @OrderId;
END
GO

-- Змінює статус і перевіряє допустимість переходу:
-- Created -> AwaitingStock | Cancelled, AwaitingStock -> Confirmed | Cancelled,
-- Confirmed -> Shipped | Cancelled. Недопустимий перехід — керована помилка 50003.
CREATE PROCEDURE dbo.usp_ChangeOrderStatus
    @OrderId   INT,
    @NewStatus INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnTran BIT = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

    BEGIN TRY
        IF @OwnTran = 1 BEGIN TRANSACTION;

        DECLARE @Current INT =
            (SELECT Status FROM dbo.Orders WITH (UPDLOCK, ROWLOCK) WHERE Id = @OrderId AND IsDeleted = 0);

        IF @Current IS NULL
            THROW 50002, 'Order not found', 1;

        DECLARE @Allowed BIT = 0;
        IF (@Current = 0 AND @NewStatus IN (1, 4)) SET @Allowed = 1;
        IF (@Current = 1 AND @NewStatus IN (2, 4)) SET @Allowed = 1;
        IF (@Current = 2 AND @NewStatus IN (3, 4)) SET @Allowed = 1;

        IF @Allowed = 0
            THROW 50003, 'Status transition is not allowed', 1;

        UPDATE dbo.Orders
        SET Status = @NewStatus, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @OrderId;

        IF @OwnTran = 1 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @OwnTran = 1 AND @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE PROCEDURE dbo.usp_GetOrdersByCustomer
    @CustomerId UNIQUEIDENTIFIER,
    @Skip INT = 0,
    @Take INT = 20
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, CustomerId, Status, TotalAmount, CreatedAt, UpdatedAt
    FROM dbo.Orders
    WHERE CustomerId = @CustomerId AND IsDeleted = 0
    ORDER BY CreatedAt DESC, Id DESC
    OFFSET @Skip ROWS FETCH NEXT @Take ROWS ONLY;
END
GO

-- Повертає кількість змінених рядків (0 — замовлення не існує або вже видалене)
CREATE PROCEDURE dbo.usp_SoftDeleteOrder
    @OrderId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Orders
    SET IsDeleted = 1, UpdatedAt = SYSUTCDATETIME()
    WHERE Id = @OrderId AND IsDeleted = 0;

    SELECT @@ROWCOUNT;
END
GO
