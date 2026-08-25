using Npgsql;
using Scalar.AspNetCore;
using Travel.API.Database;
using Travel.API.Endpoints;
using Travel.API.Providers;
using Travel.API.Repositories;
using Travel.API.Services;

var builder = WebApplication.CreateBuilder(args);

// CORS Configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

// OpenAPI Configuration
builder.Services.AddOpenApi();

// PostgreSQL + pgvector Configuration
var dataSource = ConfigureDatabase(builder.Services, builder.Configuration);

// AI Providers Configuration (Embedding & Chat)
ConfigureAIProviders(builder.Services, builder.Configuration);

// Application Services
builder.Services.AddScoped<IChatService, ChatService>();

var app = builder.Build();

// Initialize Database (Create tables if not exist)
try
{
    await DatabaseInitializer.InitializeAsync(dataSource);
    
    // Optional: Seed sample data (only if you want)
    if (app.Environment.IsDevelopment())
    {
        await DatabaseInitializer.SeedSampleDataAsync(dataSource);
    }
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "Error initializing database");
    throw;
}

// HTTP Request Pipeline
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.Title = "Travel Semantic Search API";
        options.WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
        options.WithSidebar(true);
        options.WithTheme(ScalarTheme.Purple);
    });
}

app.UseCors("AllowAll");

// API Endpoints
app.MapEmbeddingTest();
app.MapChatEndPoints();
app.MapSemanticData();
app.MapSemanticSearch();
app.MapGet("/healthz", () => Results.Ok(new { status = "Healthy", timestamp = DateTime.UtcNow }))
    .WithName("HealthCheck")
    .WithDescription("Health check endpoint");

app.Run();

// Helper Methods
static NpgsqlDataSource ConfigureDatabase(IServiceCollection services, IConfiguration configuration)
{
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(configuration.GetConnectionString("PgVector"));
    dataSourceBuilder.UseVector();
    var dataSource = dataSourceBuilder.Build();
    
    services.AddSingleton(dataSource);
    services.AddSingleton<IPgVectorRepository, PgVectorRepository>();
    
    return dataSource;
}

static void ConfigureAIProviders(IServiceCollection services, IConfiguration configuration)
{
    var provider = configuration["EmbeddingProvider"]?.ToLowerInvariant() ?? "Ollama";

    switch (provider)
    {
        case "openai":
            RegisterOpenAIProviders(services, configuration);
            break;

        case "azureopenai":
            RegisterAzureOpenAIProviders(services, configuration);
            break;

        default:
            RegisterOllamaProviders(services, configuration);
            break;
    }
}

static void RegisterOpenAIProviders(IServiceCollection services, IConfiguration configuration)
{
    var baseUrl = configuration["OpenAI:BaseUrl"] ?? "https://api.openai.com/v1/";
    var apiKey = configuration["OpenAI:ApiKey"];

    services.AddHttpClient<IEmbeddingProvider, OpenAIEmbeddingProvider>(client =>
    {
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        client.Timeout = TimeSpan.FromSeconds(60);
    });

    services.AddHttpClient<IChatProvider, OpenAIChatProvider>(client =>
    {
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        client.Timeout = TimeSpan.FromSeconds(60);
    });
}

static void RegisterAzureOpenAIProviders(IServiceCollection services, IConfiguration configuration)
{
    var endpoint = configuration["AzureOpenAI:EndPoint"]
        ?? throw new InvalidOperationException("Missing AzureOpenAI:EndPoint");
    var apiKey = configuration["AzureOpenAI:ApiKey"]
        ?? throw new InvalidOperationException("Missing AzureOpenAI:ApiKey");

    services.AddHttpClient<IEmbeddingProvider, OpenAIEmbeddingProvider>(client =>
    {
        client.BaseAddress = new Uri(endpoint);
        client.DefaultRequestHeaders.Add("api-key", apiKey);
        client.Timeout = TimeSpan.FromSeconds(60);
    });

    services.AddHttpClient<IChatProvider, OpenAIChatProvider>(client =>
    {
        client.BaseAddress = new Uri(endpoint);
        client.DefaultRequestHeaders.Add("api-key", apiKey);
        client.Timeout = TimeSpan.FromSeconds(60);
    });
}

static void RegisterOllamaProviders(IServiceCollection services, IConfiguration configuration)
{
    var baseUrl = configuration["Ollama:BaseUrl"] ?? "http://ollama:11434/";

    services.AddHttpClient<IEmbeddingProvider, OllamaEmbeddingProvider>(client =>
    {
        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromMinutes(5);
    });

    services.AddHttpClient<IChatProvider, OllamaChatProvider>(client =>
    {
        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromMinutes(5);
    });
}