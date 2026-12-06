var builder = DistributedApplication.CreateBuilder(args);

// SQL Server у контейнері. Ім'я бази збігається з іменем рядка підключення в appsettings.json
// сервісу (ConnectionStrings:OrdersDb), тому Aspire передає його в API змінною оточення
// ConnectionStrings__OrdersDb, і код сервісу змінювати не потрібно.
// Базу, створену порожньою, API наповнює сам під час старту (db/p1: схема, процедури, сід).
//
// Варіант для вже наявної бази з Лаб. 01 замість контейнера:
//   var ordersDb = builder.AddConnectionString("OrdersDb");
var sql = builder.AddSqlServer("sql");
var ordersDb = sql.AddDatabase("OrdersDb");

builder.AddProject<Projects.Orders_Api>("orders-api")
    .WithReference(ordersDb)
    .WaitFor(ordersDb);

builder.Build().Run();
