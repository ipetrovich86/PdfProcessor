using System.Reflection;
using Microsoft.OpenApi.Models;
using PdfProcessor.Api.Data;
using PdfProcessor.Api.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "PDF Processor API",
        Version     = "v1",
        Description = "REST API for uploading PDF documents and extracted text content."
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is required.");

builder.Services.AddScoped<IDocumentRepository>(_ => new DocumentRepository(connectionString));
builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "PDF Processor API v1");
    c.RoutePrefix = string.Empty;
});

app.MapControllers();

app.Run();
