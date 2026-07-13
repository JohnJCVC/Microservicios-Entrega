using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Api.Facturacion.Data;
using Api.Facturacion.Models;

namespace Api.Facturacion.Services;

public class ProductProcessorService : BackgroundService
{
    private readonly ServiceBusClient _serviceBusClient;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ProductProcessorService> _logger;
    private ServiceBusProcessor? _processor;

    public ProductProcessorService(
        ServiceBusClient serviceBusClient,
        IServiceProvider serviceProvider,
        ILogger<ProductProcessorService> logger)
    {
        _serviceBusClient = serviceBusClient;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = _serviceBusClient.CreateProcessor("products-queue", new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false
        });

        _processor.ProcessMessageAsync += HandleMessageAsync;
        _processor.ProcessErrorAsync += HandleErrorAsync;

        _logger.LogInformation("Iniciando procesamiento de productos en Facturación...");
        await _processor.StartProcessingAsync(stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);

        _logger.LogInformation("Deteniendo procesamiento de productos en Facturación...");
        await _processor.StopProcessingAsync(stoppingToken);
    }

    private async Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        try
        {
            var body = args.Message.Body.ToString();
            _logger.LogInformation($"Facturación recibió producto: {body}");

            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            var productId = root.GetProperty("Id").GetInt32();
            var quantity = root.GetProperty("Quantity").GetInt32();

            using (var scope = _serviceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
                
                var processedProduct = new ProcessedProduct
                {
                    ProductId = productId,
                    QuantityBilled = quantity,
                    ProcessedDate = DateTime.UtcNow
                };

                dbContext.ProcessedProducts.Add(processedProduct);
                await dbContext.SaveChangesAsync(args.CancellationToken);
            }

            // Enviar mensaje a la otra cola indicando el id del producto
            var sender = _serviceBusClient.CreateSender("processed-products-queue");
            var notification = JsonSerializer.Serialize(new { ProductId = productId });
            var serviceBusMessage = new ServiceBusMessage(notification)
            {
                ContentType = "application/json"
            };
            await sender.SendMessageAsync(serviceBusMessage, args.CancellationToken);
            _logger.LogInformation($"Producto {productId} guardado en Facturación y enviado a processed-products-queue.");

            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar el mensaje en Facturación.");
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private Task HandleErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, $"Error en el receptor de Service Bus (Facturación): {args.ErrorSource}");
        return Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor != null)
        {
            await _processor.DisposeAsync();
        }
        await base.StopAsync(cancellationToken);
    }
}
