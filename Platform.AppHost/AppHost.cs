var builder = DistributedApplication.CreateBuilder(args);

// Один SQL Server у контейнері, у ньому — окрема база на кожен сервіс. Імена баз збігаються з
// іменами рядків підключення в appsettings.json сервісів (ConnectionStrings:OrdersDb та
// ConnectionStrings:CatalogDb), тому Aspire передає їх у сервіси змінними оточення
// ConnectionStrings__<ім'я>, і код сервісів змінювати не потрібно.
//
// Orders сам наповнює порожню базу скриптами з db/p1 під час старту, Catalog застосовує
// міграції EF Core й сідить дані (див. Program.cs обох сервісів).
//
// Варіант для вже наявних баз замість контейнера:
//   var ordersDb = builder.AddConnectionString("OrdersDb");
var sql = builder.AddSqlServer("sql");
var ordersDb = sql.AddDatabase("OrdersDb");
var catalogDb = sql.AddDatabase("CatalogDb");

builder.AddProject<Projects.Orders_Api>("orders-api")
    .WithReference(ordersDb)
    .WaitFor(ordersDb);

builder.AddProject<Projects.Catalog_Api>("catalog-api")
    .WithReference(catalogDb)
    .WaitFor(catalogDb);

// Відгуки живуть у MongoDB: окремий контейнер і база ReviewsDb. Ім'я ресурсу бази збігається з
// іменем рядка підключення ConnectionStrings:ReviewsDb, який читає Reviews.Infrastructure
// (на нього перевизначається MongoDb:ConnectionString з appsettings.json). Індекси й початкові
// дані сервіс створює сам під час старту.
var mongo = builder.AddMongoDB("mongo");
var reviewsDb = mongo.AddDatabase("ReviewsDb");

builder.AddProject<Projects.Reviews_WebApi>("reviews-api")
    .WithReference(reviewsDb)
    .WaitFor(reviewsDb);

builder.Build().Run();
