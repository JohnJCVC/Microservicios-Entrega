using Api.Ordenes.Data;
using Azure.Messaging.ServiceBus;
using System.Text.Json;

namespace Api.Ordenes.Services;

public class ProcessedProductConsumerService : BackgroundService
{
    private readonly ServiceBusClient _serviceBusClient;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ProcessedProductConsumerService> _logger;
    private ServiceBusProcessor? _processor;

    public ProcessedProductConsumerService(
        ServiceBusClient serviceBusClient,
        IServiceProvider serviceProvider,
        ILogger<ProcessedProductConsumerService> logger)
    {
        _serviceBusClient = serviceBusClient;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = _serviceBusClient.CreateProcessor("processed-products-queue", new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false
        });

        _processor.ProcessMessageAsync += HandleMessageAsync;
        _processor.ProcessErrorAsync += HandleErrorAsync;

        _logger.LogInformation("Iniciando escucha de productos procesados en Órdenes...");
        await _processor.StartProcessingAsync(stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);

        _logger.LogInformation("Deteniendo escucha de productos procesados en Órdenes...");
        await _processor.StopProcessingAsync(stoppingToken);
    }

    private async Task HandleMessageAsync(ProcessMessageEventArgs args)
    {
        try
        {
            var body = args.Message.Body.ToString();
            _logger.LogInformation("Órdenes recibió notificación: {Body}", body);

            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            var productId = root.GetProperty("ProductId").GetInt32();

            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            var product = await dbContext.Products.FindAsync(new object?[] { productId }, args.CancellationToken);

            if (product is null)
            {
                _logger.LogWarning("No se encontró el producto {ProductId} para actualizar", productId);
                await args.CompleteMessageAsync(args.Message);
                return;
            }

            product.Status = "Procesado";
            product.ModifiedDate = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(args.CancellationToken);

            _logger.LogInformation("Producto {ProductId} actualizado a Procesado", productId);
            await args.CompleteMessageAsync(args.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al procesar la notificación de producto procesado en Órdenes.");
            await args.AbandonMessageAsync(args.Message);
        }
    }

    private Task HandleErrorAsync(ProcessErrorEventArgs args)
    {
        _logger.LogError(args.Exception, "Error en el receptor de Service Bus (Órdenes): {ErrorSource}", args.ErrorSource);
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
