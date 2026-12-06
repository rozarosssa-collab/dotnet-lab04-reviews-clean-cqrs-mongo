# Platform — інтернет-магазин кави (Лаб. 02: Orders, ADO.NET + Dapper)

Навчальна платформа з курсу «Технології .NET». У цьому стані репозиторію реалізовано
мікросервіс **Orders** — вертикаль від бази даних до API на тришаровій архітектурі.

| | |
|---|---|
| Автор | Владислав Курашев, група 344Б, кафедра КН, ЧНУ |
| Платформа | .NET 10, Aspire 17 |
| Рішення | `Platform.slnx` |

## Домен

Магазин кави та кавового обладнання. Виділено три незалежні контексти (докладно — у
[docs/contexts.md](docs/contexts.md)): замовлення (SQL Server, ADO.NET + Dapper), каталог
(SQL Server, EF Core) і відгуки (MongoDB). У цій лабораторній працює лише контекст
**замовлень**; скрипти двох інших баз лежать у `db/p2` і `db/p3`.

### Політика дублювання даних

| Дані | Власник | Де ще зберігаються | Спосіб | Чому так |
|---|---|---|---|---|
| Назва товару | Каталог | `OrderItems.ProductName` | знімок на момент замовлення | назва в каталозі може змінитися, а в замовленні має лишитися та, яку бачив покупець |
| Назва товару | Каталог | `reviews.productName` | знімок при створенні відгуку | щоб показати відгук без звернення до каталогу |
| Ціна | Каталог | `OrderItems.UnitPrice` | знімок на момент замовлення | ціна історична, перерахунку заднім числом бути не може |
| Назва й ціна товару | Каталог | `ProductSnapshots` (Orders) | локальна копія | сервіс замовлень бере з неї значення для знімка в позиції й не залежить від доступності каталогу |
| Факт покупки | Замовлення | `reviews.isVerifiedPurchase` | позначка при створенні відгуку | щоб не ходити в сервіс замовлень на кожен показ відгуку |
| Залишок | Каталог | — | не дублюється | єдине джерело правди, змінюється тільки каталогом |
| Ім'я покупця | Замовлення | `reviews.author.displayName` | знімок при створенні відгуку | відгук читається частіше, ніж змінюється ім'я |

Рядок про `ProductSnapshots` додано в Лаб. 02: у базі замовлень не було таблиці товарів,
з якої можна взяти назву й ціну для знімка. Залишку в ній немає — через це перевірка
«замовити більше, ніж є на складі» з методички тут неможлива (див. [«Перевірки»](#перевірки)).

## Структура рішення

```
Platform.AppHost/        оркестрація Aspire (AppHost.cs): SQL Server + Orders.Api
Services/Orders/
  Orders.Api/            контролери, Program.cs, appsettings.json, обробка помилок, middleware
  Orders.Bll/            сервіси, DTO, профілі AutoMapper, валідація
  Orders.Dal/            IGenericRepository<T>, репозиторії (ADO.NET, Dapper), Unit of Work
  Orders.Domain/         моделі, доменні винятки, константи
  Orders.Tests/          юніт-тести BLL і конфігурації AutoMapper
db/p1 db/p2 db/p3        скрипти розгортання баз
docs/                    опис контекстів і схем
```

Залежності спрямовані в один бік: `Api → Bll → Dal`; `Domain` підключають і `Dal`, і `Bll`.
Контролер звертається лише до сервісу, SQL існує тільки в `Orders.Dal`.

| Репозиторій | Реалізація | Особливість |
|---|---|---|
| `PaymentRepository` | чистий ADO.NET (`SqlCommand`, `SqlDataReader`) | свідомо **не** успадковує `IGenericRepository<T>`: ключ оплати — `OrderId` |
| `OrderRepository` | Dapper, `BaseDapperRepository<Order>` | multi-mapping `Order` + `OrderItem`, виклик процедур |
| `ProductRepository` | Dapper, `BaseDapperRepository<Product>` | знімки товарів |

## Запуск

Потрібні: .NET 10 SDK і запущений Docker.

```bash
dotnet run --project Platform.AppHost
```

AppHost піднімає SQL Server у контейнері, створює базу `OrdersDb` і запускає `Orders.Api`.
Посилання на Aspire Dashboard виводиться в консоль. Сервіс слухає `http://localhost:5180`,
Swagger — `http://localhost:5180/swagger`.

Порожню базу API готує сам під час старту (`Database:InitializeOnStartup` в
`appsettings.json`): якщо таблиці `Orders` ще немає, виконуються `db/p1/schema.sql`,
`procedures.sql` і `seed.sql`. Якщо таблиця є, нічого не змінюється, тому наявні дані
не втрачаються. Тестові дані: покупець `11111111-1111-1111-1111-111111111111`, замовлення
№ 1 та товари 1, 2, 3.

> Образ SQL Server збирається під x64, тож на Apple Silicon він працює через емуляцію
> Rosetta в Docker Desktop; перший запуск повільніший.

### Рядок підключення

Береться з `ConnectionStrings:OrdersDb` в `Orders.Api/appsettings.json`; перевизначається
змінною оточення (подвійне підкреслення замість двокрапки):

```bash
export ConnectionStrings__OrdersDb="Server=localhost,1433;Database=OrdersDb;User Id=sa;Password=<пароль>;TrustServerCertificate=True;"
```

Під Aspire цю змінну виставляє AppHost: ім'я ресурсу бази (`OrdersDb`) збігається з іменем
рядка підключення. Щоб використати наявну базу з Лаб. 01 замість контейнера, у
`Platform.AppHost/AppHost.cs` замініть контейнерний варіант на
`builder.AddConnectionString("OrdersDb")`.

### Розгортання бази вручну

```bash
sqlcmd -S localhost -d OrdersDb -i db/p1/schema.sql -i db/p1/procedures.sql -i db/p1/seed.sql
```

> `schema.sql` починається з `DROP TABLE` — він стирає наявні таблиці. `seed.sql`
> ідемпотентний. Вимкнути автоініціалізацію можна параметром
> `Database__InitializeOnStartup=false`.

### AutoMapper

Починаючи з версії 15 AutoMapper потребує ліцензійного ключа (безкоштовна Community-редакція
для навчання). Ключ береться з `AutoMapper:LicenseKey`; без нього сервіс працює, але в лог
потрапляє попередження про відсутність ліцензії.

## API

| Метод і шлях | Призначення | Успіх | Помилки |
|---|---|---|---|
| `GET /api/orders/{id}` | замовлення з позиціями | 200 | 404 |
| `GET /api/orders?customerId=&skip=&take=` | замовлення покупця (без позицій) | 200 | 400 |
| `POST /api/orders` | створити замовлення | 201 + `Location` | 400 |
| `POST /api/orders/{id}/confirm` | підтвердити й оплатити (транзакція) | 204 | 400, 404, 409 |
| `POST /api/orders/{id}/cancel` | скасувати | 204 | 404, 409 |
| `GET /api/orders/{id}/payment` | оплата замовлення | 200 | 404 |
| `DELETE /api/orders/{id}` | м'яке видалення | 204 | 404 |
| `GET/POST /api/products`, `GET/PUT/DELETE /api/products/{id}` | знімки товарів | 200/201/204 | 400, 404, 409 |

### Приклади запитів

```bash
# замовлення покупця із сіду
curl "http://localhost:5180/api/orders?customerId=11111111-1111-1111-1111-111111111111"

# створення: назву й ціну позицій сервіс бере з таблиці товарів
curl -i -X POST http://localhost:5180/api/orders -H "Content-Type: application/json" \
  -d '{"customerId":"11111111-1111-1111-1111-111111111111","items":[{"productId":1,"quantity":1},{"productId":3,"quantity":2}]}'

# підтвердження: статус і оплата змінюються в одній транзакції
curl -i -X POST http://localhost:5180/api/orders/2/confirm -H "Content-Type: application/json" \
  -d '{"paymentMethod":"Card"}'

# неіснуючий Id -> 404 ProblemDetails
curl -i http://localhost:5180/api/orders/9999

# повторне підтвердження -> 409 ProblemDetails
curl -i -X POST http://localhost:5180/api/orders/2/confirm -H "Content-Type: application/json" \
  -d '{"paymentMethod":"Card"}'
```

### Від помилки процедури до HTTP-статусу

| Джерело | Номер | Виняток DAL | Статус |
|---|---|---|---|
| `usp_ChangeOrderStatus`: замовлення не знайдено | 50002 | `NotFoundException` | 404 |
| `usp_ChangeOrderStatus`: недопустимий перехід | 50003 | `BusinessConflictException` | 409 |
| `usp_CreateOrder`: порожній набір позицій | 50001 | — (BLL перевіряє раніше) | 400 |
| порушення UNIQUE / PK | 2601, 2627 | `BusinessConflictException` | 409 |
| порушення FK при записі оплати | 547 | `NotFoundException` | 404 |
| DataAnnotations на DTO | — | — | 400 (`ValidationProblemDetails`) |
| `ValidationException` з BLL | — | — | 400 |

Усі помилки повертаються у форматі ProblemDetails (RFC 9457) з полем `traceId`; винятки
домену перетворює єдиний `DomainExceptionHandler`. Номери помилок процедур — власні, з
`db/p1/procedures.sql`; вони відрізняються від прикладу в методичці (там 50001 — «не
знайдено», у цій базі — 50002).

## Транзакції

Unit of Work відкриває **одне** з'єднання на HTTP-запит (реєстрація `Scoped`) і керує
однією `SqlTransaction`. Репозиторії отримують це з'єднання та делегат на поточну
транзакцію, тому всі їхні команди виконуються в одній транзакції.

| Операція | Репозиторії | Що відкочується |
|---|---|---|
| `POST /api/orders` | `Orders`, `Products` | заголовок і вже додані позиції, якщо наступний товар не знайдено |
| `POST /api/orders/{id}/confirm` | `Orders`, `Payments` | зміна статусу, якщо оплату не вдалося записати |

**Рівень ізоляції — `ReadCommitted`** (типовий для SQL Server). Він не дозволяє читати
незафіксовані зміни й не тримає блокування читання до кінця транзакції. Вищі рівні
(`RepeatableRead`, `Serializable`) прибирають аномалії неповторного читання та фантомів,
але довше тримають блокування, а отже збільшують ризик взаємних блокувань (deadlock).
Для операцій цього сервісу це зайве: статус змінюється процедурою з `UPDLOCK, ROWLOCK`,
яка серіалізує конкурентні зміни одного замовлення, а решта рядків читається один раз.

Таймаути: `SqlCommand` і Dapper використовують типові 30 с на команду; час очікування
з'єднання — типові 15 с. Процедури працюють і всередині транзакції Unit of Work (власну
вони відкривають, лише коли зовнішньої немає), і самостійно.

## Тести

```bash
dotnet test Services/Orders/Orders.Tests
```

Юніт-тести BLL (NSubstitute): підтвердження неіснуючого замовлення → `NotFoundException`,
повторне підтвердження → `BusinessConflictException`, відкат при помилці в другому
репозиторії, знімок назви й ціни, а також `AssertConfigurationIsValid` для AutoMapper.
Інтеграційних тестів проти БД у репозиторії немає: транзакційний відкат перевірено вручну
(див. нижче).

## Перевірки

Кожну можна повторити в Swagger (`/swagger`) або через curl.

| Перевірка | Як | Очікується |
|---|---|---|
| значення зі спецсимволом | `POST /api/products` з `"name":"O'Brien"` | 201, помилки SQL немає |
| неіснуючий Id | `GET /api/orders/9999` | 404 ProblemDetails |
| повторне підтвердження | двічі `POST /api/orders/{id}/confirm` | 204, потім 409 ProblemDetails |
| відкат створення | `POST /api/orders` із двома позиціями, друга — `productId: 999` | 400; у `Orders` і `OrderItems` кількість рядків не змінилась |
| відкат підтвердження | замовлення, для якого в `OrderPayments` уже є запис | 409; статус замовлення лишається `Created` |
| ресурси в Dashboard | `dotnet run --project Platform.AppHost` | `orders-api`, `sql`, `OrdersDb` у стані Running |

**Відмінність від методички.** Приклад з методички перевіряє відкат так: замовити більше
товару, ніж є на складі. Залишок на складі належить каталогу й за політикою дублювання
в базі замовлень не зберігається, тому така перевірка тут неможлива. Для демонстрації
використано два інші сценарії з таблиці: невідомий товар у другій позиції замовлення та
дубль оплати під час підтвердження.
