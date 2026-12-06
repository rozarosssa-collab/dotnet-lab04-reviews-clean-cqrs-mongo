using Reviews.Application;
using Reviews.Application.Mapping;
using Reviews.Infrastructure;
using Reviews.WebApi.ExceptionHandling;
using Reviews.WebApi.Mapping;
using Reviews.WebApi.Middleware;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// структуроване логування: CorrelationId і RequestPath додає middleware
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}"));

// кожен шар реєструє себе власним методом розширення
builder.Services
    .AddApplication(builder.Configuration)          // MediatR, behaviors, валідатори
    .AddInfrastructure(builder.Configuration);      // MongoDB: контекст, репозиторії, індекси, сідінг

// профілі: сутність → DTO (Application) і модель запиту → команда (WebApi);
// без ліцензійного ключа AutoMapper працює, але пише в лог попередження
builder.Services.AddAutoMapper(cfg =>
{
    cfg.LicenseKey = builder.Configuration["LuckyPenny:LicenseKey"];
    cfg.AddMaps(typeof(ReviewMappingProfile).Assembly, typeof(ReviewProfile).Assembly);
});

// порожнє поле має дійти до валідатора MediatR, щоб усі помилки мали єдиний формат
builder.Services.AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
{
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddHealthChecks()
    .AddMongoDb(sp => sp.GetRequiredService<MongoDB.Driver.IMongoClient>(), name: "mongodb");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// логер запитів стоїть зовні обробника винятків і бачить уже готовий статус
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
