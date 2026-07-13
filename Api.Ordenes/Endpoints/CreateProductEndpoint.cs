using FastEndpoints;
using FluentValidation;
using Api.Ordenes.Data;
using Api.Ordenes.Models;
using Azure.Messaging.ServiceBus;
using System.Text.Json;

namespace Api.Ordenes.Endpoints;

public class CreateProductRequest
{
    public required string Name { get; set; }
    public int Quantity { get; set; }
}

public class CreateProductValidator : Validator<CreateProductRequest>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del producto es obligatorio.");
        
        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("La cantidad debe ser mayor a 0.");
    }
}

public class CreateProductResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public int Quantity { get; set; }
    public string Status { get; set; } = default!;
}

public class CreateProductEndpoint : Endpoint<CreateProductRequest, CreateProductResponse>
{
    private readonly OrdersDbContext _dbContext;
    private readonly ServiceBusClient _serviceBusClient;

    public CreateProductEndpoint(OrdersDbContext dbContext, ServiceBusClient serviceBusClient)
    {
        _dbContext = dbContext;
        _serviceBusClient = serviceBusClient;
    }

    public override void Configure()
    {
        Post("/api/products");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CreateProductRequest req, CancellationToken ct)
    {
        var product = new Product
        {
            Name = req.Name,
            Quantity = req.Quantity,
            Status = "Pendiente",
            CreatedDate = DateTime.UtcNow,
            ModifiedDate = DateTime.UtcNow
        };

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync(ct);

        // Send a message to the Azure Service Bus queue
        var sender = _serviceBusClient.CreateSender("products-queue");
        var messageBody = JsonSerializer.Serialize(product);
        var message = new ServiceBusMessage(messageBody)
        {
            ContentType = "application/json"
        };
        await sender.SendMessageAsync(message, ct);

        var response = new CreateProductResponse
        {
            Id = product.Id,
            Name = product.Name,
            Quantity = product.Quantity,
            Status = product.Status
        };

        await SendAsync(response, statusCode: 201, ct);
    }
}
