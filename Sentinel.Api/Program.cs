using Sentinel.Infrastructure;
using Sentinel.Application;
using Sentinel.Api.Exceptions;
using Sentinel.Api.Security;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("SentinelDb")
    ?? throw new InvalidOperationException(
        "Строка подключения SentinelDb не настроена.");

var ownerKey = OwnerKey.Load(builder.Configuration[OwnerKey.FileSetting]);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);
if (builder.Configuration.GetValue<bool>("Monitoring:Enabled"))
    builder.Services.AddHostedService<Sentinel.Api.Monitoring.MonitoringWorker>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();


if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseOwnerKey(ownerKey);

app.UseAuthorization();

app.MapControllers();

app.Run();

// точка входа доступна WebApplicationFactory для интеграционных тестов
public partial class Program
{
}
