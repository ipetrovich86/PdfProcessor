using PdfProcessor.Worker.Data;
using PdfProcessor.Worker.Services;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((ctx, services) =>
    {
        var connectionString = ctx.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");

        services.AddSingleton<IDocumentRepository>(new DocumentRepository(connectionString));
        services.AddSingleton<PdfTextExtractor>();
        services.AddHostedService<PdfConsumer>();
    })
    .Build();

await host.RunAsync();
