using OrderApi.Clients;
using OrderApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddProblemDetails();

// BEST PRACTICE (Singleton In-Memory Store):
// Uygulama çalıştığı sürece sipariş listesinin korunması için Singleton kaydedilir.
builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();

// BEST PRACTICE (Fail-Fast Configuration & Typed HttpClient):
// Servis adresini kod içine gömmek (hardcode) yerine `appsettings.json` (`Services:InventoryApi`)
// üzerinden okuyoruz. Ayar eksikse uygulama açılışında hemen hata vererek (fail-fast) yanlış yapılandırmayı yakalarız.
// Timeout değerinin 5 saniye ile sınırlandırılması, yavaşlayan bir alt servisin tüm thread havuzunu kilitlemesini önler.
var inventoryBaseUrl = builder.Configuration["Services:InventoryApi"];
if (string.IsNullOrWhiteSpace(inventoryBaseUrl))
{
    throw new InvalidOperationException("Configuration key 'Services:InventoryApi' is missing or empty.");
}

builder.Services.AddHttpClient<IInventoryClient, InventoryClient>(client =>
{
    client.BaseAddress = new Uri(inventoryBaseUrl, UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
