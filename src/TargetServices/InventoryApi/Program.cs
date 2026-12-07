using InventoryApi.Chaos;
using InventoryApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();


builder.Services.AddHealthChecks()
    .AddCheck<ChaosHealthCheck>("chaos");

builder.Services.AddProblemDetails();

builder.Services.AddSingleton<IInventoryStore, InMemoryInventoryStore>();

builder.Services.AddSingleton<ChaosState>();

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

app.UseMiddleware<ChaosMiddleware>();

app.MapHealthChecks("/health");

app.MapControllers();

app.Run();
