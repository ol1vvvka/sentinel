using Sentinel.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Получение строки подключения к PostgreSQL.
var connectionString =
    builder.Configuration.GetConnectionString("SentinelDb")
    ?? throw new InvalidOperationException(
        "Строка подключения SentinelDb не настроена.");

// Регистрация инфраструктурного слоя.
builder.Services.AddInfrastructure(connectionString);

// Регистрация компонентов Web API.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// Настройка HTTP-конвейера.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

// Регистрация маршрутов API-контроллеров.
app.MapControllers();

app.Run();