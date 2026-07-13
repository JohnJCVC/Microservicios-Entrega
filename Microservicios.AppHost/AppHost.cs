var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder
    .AddPostgres("postgres")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithPgAdmin(o => o.WithHostPort(5555).WithLifetime(ContainerLifetime.Persistent));

var bdOrdenes = postgres.AddDatabase("bdordenes");
var bdFacturaciones = postgres.AddDatabase("bdfacturaciones");

// Add Azure Service Bus running as an emulator
var serviceBus = builder
    .AddAzureServiceBus("messaging")
    .RunAsEmulator(c => c.WithLifetime(ContainerLifetime.Persistent));

var productsQueue = serviceBus.AddServiceBusQueue("products-queue");
var processedQueue = serviceBus.AddServiceBusQueue("processed-products-queue");

// Register the ASB Emulator UI and link it to the service bus
builder.AddAsbEmulatorUi("asb-ui", serviceBus);

builder
    .AddProject<Projects.Api_Facturacion>("api-facturacion")
    .WithReference(bdFacturaciones)
    .WaitFor(bdFacturaciones)
    .WithReference(serviceBus)
    .WaitFor(serviceBus)
    .WithReference(productsQueue)
    .WaitFor(productsQueue)
    .WithReference(processedQueue)
    .WaitFor(processedQueue)
    .WithExternalHttpEndpoints();

builder  
    .AddProject<Projects.Api_Ordenes>("api-ordenes")
    .WithReference(bdOrdenes)
    .WaitFor(bdOrdenes)
    .WithReference(serviceBus)
    .WaitFor(serviceBus)
    .WithReference(productsQueue)
    .WaitFor(productsQueue)
    .WithReference(processedQueue)
    .WaitFor(processedQueue)
    .WithExternalHttpEndpoints();

builder.Build().Run();
