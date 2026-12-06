# Platform — інтернет-магазин кави (Лаб. 02–03: Orders і Catalog)

Навчальна платформа з курсу «Технології .NET». У цьому стані репозиторію реалізовано
два мікросервіси на тришаровій архітектурі: **Orders** (Лаб. 02, ADO.NET + Dapper) і
**Catalog** (Лаб. 03, EF Core Code-First).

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
Platform.AppHost/        оркестрація Aspire (AppHost.cs): SQL Server + Orders.Api + Catalog.Api
Services/Orders/
  Orders.Api/            контролери, Program.cs, appsettings.json, обробка помилок, middleware
  Orders.Bll/            сервіси, DTO, профілі AutoMapper, валідація
  Orders.Dal/            IGenericRepository<T>, репозиторії (ADO.NET, Dapper), Unit of Work
  Orders.Domain/         моделі, доменні винятки, константи
  Orders.Tests/          юніт-тести BLL і конфігурації AutoMapper
Services/Catalog/
  Catalog.Api/           контролери, Program.cs, appsettings.json, обробка помилок, Dockerfile
  Catalog.Bll/           сервіси, DTO, профіль AutoMapper, валідатори, специфікації
  Catalog.Dal/           DbContext, Configurations/, Migrations/, репозиторії, Unit of Work, Seeding/
  Catalog.Domain/        сутності з інкапсульованими правилами, доменні винятки
  Catalog.Tests/         юніт-тести сутностей, специфікацій, валідаторів і сервісів
db/p1 db/p2 db/p3        скрипти розгортання баз
docs/                    опис контекстів і схем
```

Залежності спрямовані в один бік: `Api → Bll → Dal`; `Domain` підключають і `Dal`, і `Bll`.
Контролер звертається лише до сервісу; SQL існує тільки в `Orders.Dal`, а `DbContext` — тільки в `Catalog.Dal`.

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

AppHost піднімає SQL Server у контейнері, створює бази `OrdersDb` і `CatalogDb` та запускає
обидва сервіси. Посилання на Aspire Dashboard виводиться в консоль.

| Сервіс | Адреса | Swagger |
|---|---|---|
| Orders.Api | `http://localhost:5180` | `/swagger` |
| Catalog.Api | `http://localhost:5190` | `/swagger` |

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

Для каталогу — `ConnectionStrings:CatalogDb` / `ConnectionStrings__CatalogDb`. Під Aspire ці
змінні виставляє AppHost: ім'я ресурсу бази (`OrdersDb`, `CatalogDb`) збігається з іменем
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
для навчання). Те саме стосується обох сервісів. Ключ береться з `AutoMapper:LicenseKey`; без нього сервіс працює, але в лог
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

---

# Catalog (Лаб. 03): EF Core Code-First

## Модель

| Зв'язок | Сутності | Реалізація |
|---|---|---|
| 1:N | `Category` → `Product` | зовнішній ключ `CategoryId`, без каскадного видалення |
| 1:1 | `Product` ↔ `ProductDetail` | `ProductId` — і первинний, і зовнішній ключ |
| M:N | `Product` ↔ `Tag` | явна проміжна сутність `ProductTag` зі складеним ключем і полем `AddedAt` |

Сутності не мають публічних setter-ів: ціна перевіряється в конструкторі й у `ChangePrice`,
залишок змінюється тільки `AddStock` / `RemoveStock`, видалення — `MarkDeleted`.
Для кожної сутності є окремий `IEntityTypeConfiguration<T>` (`Catalog.Dal/Configurations`),
усі вони підключаються одним рядком `ApplyConfigurationsFromAssembly` в `OnModelCreating`.
Видалені товари приховує глобальний фільтр `!IsDeleted`.

> **Відмінності від Лаб. 01.** У схемі проєкту №2 були лише зв'язки 1:N і M:N, а методичка
> вимагає ще й 1:1. Тому `Description` винесено з `Products` у нову таблицю `ProductDetails`
> (з полем `Manufacturer`), а `CHECK` на ціну став строгим: `Price > 0` (було `>= 0`).
> Обидві зміни відображено в `db/p2/schema.sql`.

## Міграції

Початкова міграція — `Catalog.Dal/Migrations/*_InitialCreate.cs` разом зі знімком моделі.
Ідемпотентний SQL-скрипт, згенерований із неї, — `db/p2/migration-InitialCreate.sql`.

```bash
dotnet tool install --global dotnet-ef

# створити міграцію (DbContext у Dal, рядок підключення — в Api)
dotnet ef migrations add InitialCreate --project Services/Catalog/Catalog.Dal --startup-project Services/Catalog/Catalog.Api

# застосувати до бази
dotnet ef database update --project Services/Catalog/Catalog.Dal --startup-project Services/Catalog/Catalog.Api

# згенерувати SQL-скрипт
dotnet ef migrations script --idempotent --project Services/Catalog/Catalog.Dal --startup-project Services/Catalog/Catalog.Api -o db/p2/migration-InitialCreate.sql
```

Застосунок також сам застосовує міграції на старті (`Database:MigrateOnStartup`, типово `true`).

## Початкові дані (ідемпотентний сідінг)

* категорії з фіксованими `Id` вставляє сама міграція (`HasData` у `CategoryConfiguration`);
* товари, мітки й зв'язки додає `DbInitializer.SeedAsync` після `MigrateAsync()`; перед вставкою
  він перевіряє наявність записів, тому повторний запуск нічого не дублює;
* поза `Production` сідінг вмикається автоматично; у `Production` його немає.

## API

| Метод і шлях | Призначення | Успіх | Помилки |
|---|---|---|---|
| `GET /api/products` | список із пошуком, фільтрами, сортуванням, пагінацією | 200 | 400 |
| `GET /api/products/{id}` | картка товару з категорією, описом, мітками (Eager Loading) | 200 | 404 |
| `POST /api/products` | створити товар | 201 + `Location` | 400, 409 |
| `PUT /api/products/{id}` | змінити назву, категорію, обсмаження, опис | 204 | 400, 404 |
| `PUT /api/products/{id}/price` | змінити ціну | 204 | 400, 404 |
| `POST /api/products/{id}/stock/add`, `.../stock/remove` | прихід і списання залишку | 204 | 400, 404, 409 |
| `DELETE /api/products/{id}` | м'яке видалення | 204 | 404 |
| `POST/DELETE /api/products/{id}/tags/{tagId}` | призначити або зняти мітку | 204 | 404, 409 |
| `GET /api/products/low-stock?threshold=` | товари з малим залишком (друга специфікація) | 200 | — |
| `GET /api/products/tagged?tag=&since=` | товари з міткою, доданою після дати (M:N) | 200 | — |
| `GET /api/categories`, `GET /api/categories/{id}`, `POST`, `DELETE` | категорії; одна категорія вантажить товари Explicit Loading | 200/201/204 | 400, 404, 409 |
| `GET/POST /api/tags` | мітки | 200/201 | 400, 409 |

### Пагінація, фільтрація, сортування

`GET /api/products?page=2&pageSize=5&search=кава&minPrice=100&maxPrice=700&categoryId=2&sortBy=price&sortDir=desc`

* `page` — з 1; `pageSize` — типово 20, максимум 100 (більше значення обрізається);
* `sortBy` — `name` (типово), `price`, `created`; `sortDir` — `asc` (типово) або `desc`; інші значення — 400;
* фільтрація, сортування й `Skip/Take` виконуються в SQL (`OFFSET ... FETCH`), до `ToListAsync()`;
* відповідь: `items`, `totalCount`, `page`, `pageSize`, `totalPages`, `hasNext`, `hasPrevious`;
  ті самі підсумки дублюються заголовками `X-Total-Count` і `X-Total-Pages`.

```bash
curl "http://localhost:5190/api/products?page=2&pageSize=5"
curl "http://localhost:5190/api/products?categoryId=2&minPrice=250&sortBy=price&sortDir=desc"
```

### Валідація

* прості правила (обов'язковість, довжина) — атрибути DataAnnotations на DTO;
* складніші (формат SKU, ціна > 0, дозволені значення сортування) — валідатори FluentValidation
  в `Catalog.Bll/Validation`; їх зареєстровано через `AddValidatorsFromAssemblyContaining` і
  викликано явно в контролері (автоматична інтеграція `AddFluentValidation` застаріла);
* правила, яким потрібна БД (категорія існує, SKU унікальний), перевіряє сервіс;
* помилки віддаються як `ValidationProblemDetails` з переліком по полях.

```bash
# порожній Name -> 400 з помилкою по полю Name
curl -i -X POST http://localhost:5190/api/products -H "Content-Type: application/json" \
  -d '{"name":"","sku":"X-1","price":10,"categoryId":1}'

# повторний SKU -> 409
curl -i -X POST http://localhost:5190/api/products -H "Content-Type: application/json" \
  -d '{"name":"Дубль","sku":"ESP-001","price":10,"categoryId":1}'
```

### Помилки

Єдиний `GlobalExceptionHandler` (`IExceptionHandler` + `AddProblemDetails`) логує кожен виняток
один раз і відображає його так:

| Виняток | Статус |
|---|---|
| `EntityNotFoundException` | 404 |
| `ValidationException` | 400 (`ValidationProblemDetails`) |
| `ConflictException`, `DomainException` | 409 |
| будь-що інше | 500; подробиці лише в Development |

`UnitOfWork.SaveChangesAsync` перетворює порушення унікальності (2601, 2627) і зовнішнього
ключа (547) на `ConflictException`, тож гонитва двох однакових SKU теж закінчується 409.

### Specification pattern

Специфікації (`Catalog.Bll/Specifications`) описують `Where`, `Include`, `OrderBy`, `Skip/Take` і
не залежать від EF: `ProductsFilterSpec` (фільтри; саме вона рахує `totalCount`),
`ProductsPageSpec` (додає `Include`, сортування, сторінку), `LowStockProductsSpec`.
Репозиторій лише застосовує їх через `WithSpecification(spec)` у `GenericRepository<T>.ListAsync`
і `CountAsync`: нова специфікація не потребує змін у репозиторії — приклад `low-stock`.

### Логування

Serilog із виводом у консоль. Кожен запис містить `CorrelationId` і `RequestPath`
(`X-Correlation-Id` також повертається у відповіді). Для категорії
`Microsoft.EntityFrameworkCore.Database.Command` ввімкнено рівень `Information` — у лозі
видно SQL-команди. Через це можна перевірити завантаження пов'язаних даних:

| Запит | SQL-запитів у лозі |
|---|---|
| `GET /api/products/{id}` (Eager Loading, `Include`/`ThenInclude`) | 1 |
| `GET /api/categories/{id}` (Explicit Loading, `Entry().Collection().Query().LoadAsync()`) | 2 |
| `GET /api/products?page=...` | 2: `COUNT(*)` і сторінка з `OFFSET ... FETCH` |

Рівні й sink-и налаштовуються в `appsettings.json` (секція `Serilog`) або змінними оточення,
наприклад `Serilog__MinimumLevel__Default=Warning`.

### Dockerfile

```bash
docker build -f Services/Catalog/Catalog.Api/Dockerfile -t catalog-api .
docker run -p 8080:8080 -e "ConnectionStrings__CatalogDb=<рядок підключення>" catalog-api
```

## Тести

```bash
dotnet test Services/Catalog/Catalog.Tests
```

Перевіряють правила сутності `Product`, специфікації (на звичайній колекції в пам'яті),
валідатори, сервіс (дубль SKU → `ConflictException`, невідома категорія, нестача залишку,
метадані пагінації) і конфігурацію AutoMapper. Інтеграційних тестів проти БД немає: SQL,
пагінацію й завантаження перевірено вручну проти SQL Server у Docker.

## Відомі обмеження

* Залишок змінюється без оптимістичної конкурентності: у таблиці `Products` немає `rowversion`
  (його не було в схемі Лаб. 01), тож два одночасні списання теоретично можуть перезаписати одне одного.
* SKU видаленого (м'яко) товару лишається зайнятим: унікальний індекс бачить і видалені рядки.
