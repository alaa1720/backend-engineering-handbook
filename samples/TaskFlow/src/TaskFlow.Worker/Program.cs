using TaskFlow.Infrastructure;
using TaskFlow.Infrastructure.Messaging;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<RabbitMqIntegrationEventConsumer>();

var host = builder.Build();
await host.RunAsync();