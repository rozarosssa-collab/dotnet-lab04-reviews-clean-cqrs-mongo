# Platform — інтернет-магазин кави (Лаб. 02–04: Orders, Catalog, Reviews)

Навчальна платформа з курсу «Технології .NET». У цьому стані репозиторію реалізовано три
мікросервіси: **Orders** (Лаб. 02, ADO.NET + Dapper) і **Catalog** (Лаб. 03, EF Core Code-First)
на тришаровій архітектурі та **Reviews** (Лаб. 04, Clean Architecture + CQRS + MongoDB).

| | |
|---|---|
| Автор | Владислав Курашев, група 344Б, кафедра КН, ЧНУ |
| Платформа | .NET 10, Aspire 17 |
| Рішення | `Platform.slnx` |

## Домен

Магазин кави та кавового обладнання. Виділено три незалежні контексти (докладно — у
[docs/contexts.md](docs/contexts.md)): замовлення (SQL Server, ADO.NET + Dapper), каталог
(SQL Server, EF Core) і відгуки (MongoDB). Працюють усі три; скрипти баз лежать у `db/p1`,
`db/p2` і `db/p3`.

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
Platform.AppHost/        оркестрація Aspire (AppHost.cs): SQL Server + MongoDB + три сервіси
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
Services/Reviews/        чотири шари Clean Architecture, див. розділ «Reviews» нижче
  Reviews.Domain/        сутності, Value Objects, винятки, інтерфейси репозиторіїв
  Reviews.Application/   Commands/, Queries/, Behaviors/, Common/ (інтерфейси, PagedResult), Dto/
  Reviews.Infrastructure/ MongoDbContext, BsonClassMap, репозиторії, запити, Seeding/
  Reviews.WebApi/        контролери, Program.cs, обробка помилок, appsettings.*.json
  Reviews.Tests/         юніт-тести всіх шарів
db/p1 db/p2 db/p3        скрипти розгортання баз
docs/                    опис контекстів і схем
```

Orders і Catalog: залежності спрямовані в один бік, `Api → Bll → Dal`; `Domain` підключають і `Dal`,
і `Bll`. Контролер звертається лише до сервісу; SQL існує тільки в `Orders.Dal`, а `DbContext` — тільки
в `Catalog.Dal`. Reviews побудовано інакше (правило залежностей Clean Architecture) — див. нижче.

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

AppHost піднімає SQL Server (бази `OrdersDb`, `CatalogDb`) і MongoDB (база `ReviewsDb`) у
контейнерах та запускає всі три сервіси. Посилання на Aspire Dashboard виводиться в консоль.

| Сервіс | Адреса | Swagger |
|---|---|---|
| Orders.Api | `http://localhost:5180` | `/swagger` |
| Catalog.Api | `http://localhost:5190` | `/swagger` |
| Reviews.WebApi | `http://localhost:5200` | `/swagger` |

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

---

# Reviews (Лаб. 04): Clean Architecture, CQRS, MongoDB

Мікросервіс відгуків на товари. Колекція `reviews` — документ відгуку з вкладеними `author`, `rating`
і масивом `comments`; колекція `productStats` — денормалізована статистика товару. Структура
документів — така сама, як у `db/p3/collections.js` і `seed.js` (Лаб. 01).

## Шари й залежності

```
                 ┌────────────────────────────┐
                 │        Reviews.WebApi      │  контролери, Program.cs, ProblemDetails
                 └───────┬─────────────┬──────┘
         (лише AddInfrastructure)      │
                 ┌───────▼───────┐     │
                 │ Infrastructure│     │  MongoDB.Driver, BsonClassMap, репозиторії, індекси, сідінг
                 └───────┬───────┘     │
                         │       ┌─────▼──────┐
                         └──────►│ Application│  команди, запити, behaviors, валідатори, інтерфейси
                                 └─────┬──────┘
                                       │
                                 ┌─────▼──────┐
                                 │   Domain   │  сутності, Value Objects, винятки, інтерфейси репозиторіїв
                                 └────────────┘
```

| Проєкт | Посилається на | NuGet |
|---|---|---|
| `Reviews.Domain` | нікого | `MongoDB.Bson` (лише `ObjectId`; драйвера БД немає) |
| `Reviews.Application` | `Domain` | MediatR, FluentValidation (+ DI extensions), AutoMapper |
| `Reviews.Infrastructure` | `Application` (і `Domain` через нього) | `MongoDB.Driver`, `Options.ConfigurationExtensions` |
| `Reviews.WebApi` | `Application`, `Infrastructure` (лише для `AddInfrastructure`) | Swashbuckle, Serilog, `AspNetCore.HealthChecks.MongoDb` |

`IMongoCollection` використовується тільки в `Reviews.Infrastructure/Persistence`. Контролери працюють
лише з `ISender` і `IMapper`, обробники — з `IReviewRepository` і `IReviewQueries`.

## Домен

| Тип | Опис |
|---|---|
| `BaseEntity` | `Id` (`ObjectId`), `CreatedAt`, `UpdatedAt`, `Version` для оптимістичної конкурентності; setter-и захищені |
| `Review : BaseEntity` | відгук: приватні setter-и, зміни лише через `Edit`, `Publish`, `AddComment`; правила перевіряють конструктор і методи |
| `ProductStats : BaseEntity` | кількість і середня оцінка опублікованих відгуків товару |
| `Comment` | вкладений елемент масиву `comments`, окремим документом не зберігається |
| `ValueObject` | база з `GetEqualityComponents`, `Equals`, `GetHashCode` |
| `Author`, `Rating` | незмінні Value Objects із валідацією в конструкторі, вкладені в документ (`author`, `rating`) |
| `DomainException`, `NotFoundException`, `ConflictException` | винятки домену |

Інтерфейси `IReviewRepository` і `IProductStatsRepository` оголошені в `Domain/Interfaces`, реалізація — в
`Infrastructure`. Читання винесене в `IReviewQueries` (`Application/Common/Interfaces`).

## CQRS

| Операція | Тип | Обробник | Результат |
|---|---|---|---|
| `CreateReviewCommand` | команда | `CreateReviewCommandHandler` | `ObjectId` рядком |
| `UpdateReviewCommand` | команда | `UpdateReviewCommandHandler` | `ReviewDetailsDto` з новою версією |
| `DeleteReviewCommand` | команда | `DeleteReviewCommandHandler` | — |
| `PublishReviewCommand` | команда | `PublishReviewCommandHandler` | — (перераховує `productStats`) |
| `AddCommentCommand` | команда | `AddCommentCommandHandler` | — |
| `GetReviewByIdQuery` | запит | `GetReviewByIdQueryHandler` | `ReviewDetailsDto` |
| `GetReviewsListQuery` | запит | `GetReviewsListQueryHandler` | `PagedResult<ReviewDto>` |
| `GetProductStatsQuery` | запит | `GetProductStatsQueryHandler` | `ProductStatsDto` |

`ICommand`, `ICommand<T>`, `IQuery<T>` — у `Application/Common/Interfaces/Messaging.cs`. Кожна команда й кожен
запит мають власний валідатор FluentValidation поруч з обробником.

### Pipeline behaviors

Порядок `AddOpenBehavior` (у `Application/DependencyInjection.cs`) = порядок виконання; перший — найзовнішній:

```
запит ─► LoggingBehavior ─► ValidationBehavior ─► PerformanceBehavior ─► обробник
```

* `LoggingBehavior` — структуровано логує запит і результат; якщо валідація відхилила запит, пише окремий
  рядок «handler was not executed»;
* `ValidationBehavior` — запускає всі валідатори, збирає **всі** помилки й кидає `ValidationException`
  *до* обробника. Правила: діапазони й довжини, коректність рядка `ObjectId` (`ObjectId.TryParse`),
  асинхронне правило з запитом до MongoDB «покупець уже залишав відгук на цей товар»;
* `PerformanceBehavior` — попереджає в лог, якщо обробник працює довше за 500 мс.

Фрагмент логу при повторному відгуку (обробник не виконувався):

```
[13:45:31 INF] 363cac5a... Handling CreateReviewCommand {"ProductId": 6, "Rating": 4, ...}
[13:45:31 WRN] 363cac5a... CreateReviewCommand rejected by validation, handler was not executed: ["ProductId: You have already reviewed this product"]
[13:45:31 WRN] 363cac5a... Request /api/reviews rejected with 400: ValidationException: ...
```

## MongoDB

### Документ

```
{
  _id: ObjectId("..."),
  createdAt: ISODate("..."), updatedAt: ISODate("..."), version: 1,
  productId: 1, productName: "Еспресо-машина",
  author: { customerId: UUID("22222222-2222-2222-2222-222222222222"), displayName: "Влад" },
  rating: { value: 5 },
  text: "Працює тихо, кава густа.",
  isPublished: true, isVerifiedPurchase: true,
  comments: [ { customerId: UUID("..."), text: "...", createdAt: ISODate("...") } ]
}
```

Мапінг описаний у `Infrastructure/Persistence/MongoMappings.cs` через `BsonClassMap` — доменні класи
не мають BSON-атрибутів. Конвенції: camelCase, ігнорування зайвих полів (документи можуть мати різний
набір полів, як `sourceChannel` у `seed.js`), `null` не записується. Приватне поле `_comments` мапиться
на `comments`; Value Objects відновлюються через конструктор. Мапінг реєструється один раз у
`AddInfrastructure`, до першого звернення до бази.

> Поле `_comments` навмисно не `readonly`: драйвер не заповнює readonly-поля під час десеріалізації, і
> коментарі зникали б при кожному читанні відгуку (а отже, і при кожному оновленні). Це перевіряє
> тест `Round_trip_restores_private_state_value_objects_and_comments`.

### Оптимістична конкурентність

`ReviewRepository.UpdateAsync` замінює документ лише за умови `{ _id, version: <прочитана версія> }` і
піднімає версію на 1. Якщо документ уже змінили — `MatchedCount == 0` → `ConflictException` → **409**.
`GET /api/reviews/{id}` віддає версію в `ETag`; `PUT` може передати її в `If-Match`
(необов'язково) — тоді застаріла версія відхиляється ще до запису.

### Читання

`ReviewQueries` не піднімає сутність: з бази вибираються лише потрібні поля (проєкція з
`$size` для кількості коментарів і розгортанням вкладених `author`/`rating`), фільтри, сортування,
`skip/limit` і підрахунок виконує MongoDB. Повнотекстовий пошук — `$text` по text-індексу;
середня оцінка — aggregation pipeline (`$match` + `$group`).

### Індекси

`IndexCreationService` (`IHostedService`) створює їх під час старту; імена й ключі збігаються з
`db/p3/collections.js`, тож скрипт і застосунок не конфліктують:

| Колекція | Індекс | Призначення |
|---|---|---|
| `reviews` | `ix_product_published_created` `{ productId: 1, isPublished: 1, createdAt: -1 }` | складений: відгуки товару, найновіші першими |
| `reviews` | `ux_product_customer` `{ productId: 1, "author.customerId": 1 }`, unique | один відгук від покупця на товар |
| `reviews` | `tx_review_text` `{ text: "text" }` | повнотекстовий пошук |
| `productStats` | `ux_product_stats` `{ productId: 1 }`, unique | один рядок статистики на товар |

### Початкові дані

`IDataSeeder` реалізують `ReviewSeeder` і `ProductStatsSeeder`: якщо колекція не порожня, нічого не
робиться, інакше `InsertManyAsync`. Тому повторний запуск не створює дублів. Вимкнути:
`MongoDb:SeedOnStartup = false` (у `appsettings.Production.json` вимкнено). Сідінг іде після створення індексів.

### Конфігурація

Секція `MongoDb` в `appsettings.json` (`ConnectionString`, `DatabaseName`, `SeedOnStartup`) і окремі значення
в `appsettings.{Development,Staging,Production}.json`. Параметри пулу й таймаутів — у рядку підключення
(`maxPoolSize`, `serverSelectionTimeoutMS`). Для Staging і Production рядок підключення порожній: його треба
передати змінною `MongoDb__ConnectionString`, інакше сервіс не стартує (є перевірка опцій). Під Aspire
рядок приходить як `ConnectionStrings:ReviewsDb` і має пріоритет.

Health check: `GET /health` (пакет `AspNetCore.HealthChecks.MongoDb`).

## API

| Метод і шлях | Команда / запит | Успіх | Помилки |
|---|---|---|---|
| `GET /api/reviews?productId=&search=&isPublished=&page=&pageSize=` | `GetReviewsListQuery` | 200 | 400 |
| `GET /api/reviews/{id}` | `GetReviewByIdQuery` | 200 + `ETag` | 400, 404 |
| `POST /api/reviews` | `CreateReviewCommand` | 201 + `Location` з рядковим ObjectId | 400, 409 |
| `PUT /api/reviews/{id}` (+ `If-Match`) | `UpdateReviewCommand` | 200 + нова версія в `ETag` | 400, 404, 409 |
| `DELETE /api/reviews/{id}` | `DeleteReviewCommand` | 204 | 400, 404 |
| `POST /api/reviews/{id}/publish` | `PublishReviewCommand` | 204 | 400, 404 |
| `POST /api/reviews/{id}/comments` | `AddCommentCommand` | 204 | 400, 404 |
| `GET /api/reviews/stats/{productId}` | `GetProductStatsQuery` | 200 | 404 |

Пагінація: `page` ≥ 1, `pageSize` від 1 до 100 (типово 20); у відповіді `items`, `totalCount`, `page`,
`pageSize`, `totalPages`, `hasNext`, `hasPrevious`.

### Помилки

`GlobalExceptionHandler` (`IExceptionHandler` + `AddProblemDetails`) перетворює винятки на `ProblemDetails`:

| Виняток | Статус |
|---|---|
| `NotFoundException` | 404 |
| `ValidationException` (FluentValidation) | 400, `ValidationProblemDetails` з усіма помилками по полях |
| `DomainException` | 400 |
| `ConflictException` (зокрема конфлікт версій) | 409 |
| `MongoWriteException` з `DuplicateKey` | 409 |
| інші `MongoWriteException` | 400 |
| `MongoConnectionException`, а також `TimeoutException` вибору сервера | 503 |
| будь-що інше | 500; подробиці лише в Development |

`TimeoutException` додано до 503, бо коли MongoDB недоступна, драйвер не кидає `MongoConnectionException`, а
після `serverSelectionTimeoutMS` кидає саме `TimeoutException` («...selecting a server...»).

## Приклади

```bash
# створити відгук -> 201, Location: .../api/reviews/<ObjectId>
curl -i -X POST http://localhost:5200/api/reviews -H "Content-Type: application/json" \
  -d '{"productId":3,"productName":"Ріжкова кавомашина Pro","customerId":"66666666-6666-6666-6666-666666666666","authorName":"Іра","rating":5,"text":"Чудова машина"}'

# Rating = 10 -> 400 ще до обробника (повторний відгук того самого покупця на той самий товар теж 400)
curl -i -X POST http://localhost:5200/api/reviews -H "Content-Type: application/json" \
  -d '{"productId":3,"productName":"X","customerId":"77777777-7777-7777-7777-777777777777","authorName":"Ол","rating":10,"text":""}'

# оптимістична конкурентність: ETag з GET, потім PUT з If-Match; другий PUT зі старою версією -> 409
curl -i http://localhost:5200/api/reviews/<id>
curl -i -X PUT http://localhost:5200/api/reviews/<id> -H "Content-Type: application/json" -H 'If-Match: "1"' \
  -d '{"rating":4,"text":"Після місяця користування"}'

# пошук по тексту, опубліковані відгуки товару, статистика
curl "http://localhost:5200/api/reviews?search=зерна"
curl "http://localhost:5200/api/reviews?productId=1&isPublished=true&page=1&pageSize=10"
curl http://localhost:5200/api/reviews/stats/1
```

Перевірка бази (контейнер MongoDB під Aspire створюється з паролем; для локального `mongo` без пароля достатньо `mongosh`):

```bash
mongosh "mongodb://localhost:27017/ReviewsDb" --eval 'db.reviews.find().pretty(); db.reviews.getIndexes()'
```

### Запуск без Aspire

```bash
docker run -d --name reviews-mongo -p 27017:27017 mongo:7
cd Services/Reviews/Reviews.WebApi && dotnet run        # http://localhost:5200, рядок підключення з appsettings.json
```

Скрипти `db/p3/collections.js` і `db/p3/seed.js` можна виконати до першого запуску
(`mongosh ReviewsDb < db/p3/collections.js`): застосунок працює з колекціями, створеними ними, і не дублює
дані та індекси.

## Тести

```bash
dotnet test Services/Reviews/Reviews.Tests
```

52 тести без бази даних: доменні правила й Value Objects (`Rating = 10` кидає `DomainException`),
валідатори й `ValidationBehavior` (обробник не викликається), обробники, повний pipeline MediatR,
конфігурація AutoMapper, структура BSON-документа (camelCase, вкладені `author`/`rating`/`comments`,
повернення стану після round-trip) і відображення винятків на HTTP-статуси. Запити до живої MongoDB
перевірено вручну (див. «Приклади»).

## Відхилення від методички і обмеження

* **`productId` — `int`**, а не `long` з прикладів: у схемі Лаб. 01 (`$jsonSchema`) поле має тип `int`, а Id товару
  в каталозі — `int`.
* **Автор — `customerId` (Guid)**, а не `AuthorId: string`: так у документі Лаб. 01 (`binData`, як `UUID()` у mongosh).
  Окрім `Author` є Value Object `Rating`; `rating` у документі — вкладений об'єкт `{ value }`.
* Другою кореневою сутністю є `ProductStats` (колекція `productStats` з Лаб. 01). Колекція `moderationLog` у цій
  лабораторній не використовується. `isVerifiedPurchase` завжди `false` для нових відгуків: сервіс
  замовлень не підключено, тож підтвердити покупку нема чим.
* Статистика `productStats` перераховується після публікації, зміни й видалення відгуку окремим кроком, не в
  одній транзакції (транзакції MongoDB потребують replica set). Між записом відгуку й статистики можлива
  коротка розбіжність; перший відгук на товар, надісланий одночасно з іншим, теоретично може отримати 409 від
  унікального індексу `ux_product_stats`.
* Не реалізовано додаткові пункти методички: курсорна пагінація, `CachingBehavior` (Лаб. 06), транзакції через
  `IClientSessionHandle`.
* MediatR 15 і AutoMapper 16 потребують ліцензійного ключа (Community — безкоштовна). Ключ береться з
  `LuckyPenny:LicenseKey` (MediatR) і `AutoMapper:LicenseKey`; без нього сервіс працює, але в лог потрапляють
  попередження.
* Замість .NET 8/9 з методички використано .NET 10 (як і в Лаб. 02–03); образ MongoDB під Aspire — `mongo:9.0`.
