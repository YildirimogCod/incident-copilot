using InventoryApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();


builder.Services.AddHealthChecks();

builder.Services.AddProblemDetails();

builder.Services.AddSingleton<IInventoryStore, InMemoryInventoryStore>();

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
