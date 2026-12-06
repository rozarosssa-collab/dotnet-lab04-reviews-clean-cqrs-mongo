# Межі контекстів і схеми даних

## Три контексти

Кожна сутність належить рівно одному контексту. Зв'язків між базами немає —
посилання зберігаються як звичайні поля з ідентифікатором.

### Замовлення (Проєкт №1, SQL Server + ADO.NET + Dapper)

```
Orders (1) ─── (N) OrderItems
Orders (1) ─── (1) OrderPayments        FK = PK залежної таблиці
Orders (N) ─── (N) Promotions           через OrderPromotions
ProductSnapshots                        самостійна довідкова таблиця (Лаб. 02)
```

- `Orders` — заголовок замовлення: покупець, статус, сума, аудит, `RowVersion`, `IsDeleted`
- `OrderItems` — позиції; `ProductId` вказує на каталог, але без `FOREIGN KEY`
- `OrderPayments` — оплата, зв'язок 1:1
- `OrderPromotions` — проміжна таблиця зв'язку M:N з полем `AppliedAt`
- `ProductSnapshots` — локальна копія назви й ціни товару з каталогу; з неї беруться
  значення для знімка в `OrderItems`. **Залишку тут немає** (див. політику дублювання в README)

Переходи статусів: `Created → AwaitingStock → Confirmed → Shipped`, з будь-якого
непідсумкового стану можливий `Cancelled`. Допустимість кожного переходу перевіряє
процедура `usp_ChangeOrderStatus`; BLL додатково перевіряє статус перед підтвердженням,
щоб повернути зрозуміле повідомлення.

### Каталог (Проєкт №2, SQL Server + EF Core)

```
Categories     (1) ─── (N) Products           1:N
Products       (1) ─── (1) ProductDetails     1:1, ProductId = PK = FK
Products       (N) ─── (N) Tags               через ProductTags (AddedAt), складений ключ
```

- `Products` — товар: `Sku` (унікальний), ціна, ступінь обсмаження, залишок, прапорець
  м'якого видалення `IsDeleted`, дати створення/зміни
- `ProductDetails` — опис і виробник; зв'язок 1:1 (у Лаб. 01 `Description` лежав у `Products`,
  у Лаб. 03 його винесено сюди, щоб мати зв'язок 1:1)
- `ProductTags` — явна проміжна сутність M:N з власним полем `AddedAt`

Унікальні поля: `Products.Sku`, `Categories.Name`, `Tags.Name`.
Обмеження: `Price > 0`, `StockQuantity >= 0`, `RoastLevel IN ('', 'light', 'medium', 'dark')`.
Схему створюють міграції EF Core; `db/p2/schema.sql` — її ручний еквівалент.

### Відгуки (Проєкт №3, MongoDB)

```
reviews        відгук + вкладений масив comments        (embedding)
productStats   денормалізована статистика товару         (гібрид)
moderationLog  журнал модерації                          (referencing)
```

- `comments` вкладені в документ відгуку, бо завжди читаються разом із ним
- `productName` — денормалізований знімок назви з каталогу
- `productStats` посилається на товар за `productId` і дублює назву для швидкого показу
- документи мають різні набори полів: у частини є `purchaseVerified`
- сервіс `Reviews` (Лаб. 04) працює з колекціями `reviews` і `productStats`; `moderationLog` у ньому не використовується
