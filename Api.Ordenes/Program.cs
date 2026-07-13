using Api.Ordenes.Data;
using Api.Ordenes.Services;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddFastEndpoints();

// Register Orders DbContext: prefer configured PostgreSQL, fallback to InMemory for local runs
var ordersConn = builder.Configuration.GetConnectionString("bdordenes");
if (string.IsNullOrWhiteSpace(ordersConn))
{
    builder.Services.AddDbContext<OrdersDbContext>(opt => opt.UseInMemoryDatabase("bdordenes"));
}
else
{
    builder.AddNpgsqlDbContext<OrdersDbContext>("bdordenes");
}

builder.AddAzureServiceBusClient("messaging");
builder.Services.AddHostedService<ProcessedProductConsumerService>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Ensure the database is created.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    await dbContext.Database.EnsureDeletedAsync();
    await dbContext.Database.EnsureCreatedAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseFastEndpoints();

app.Run();
