using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProductCatalog.Api.Data;
using ProductCatalog.Api.Models;
using Xunit;

namespace ProductCatalog.Tests;

public class ProductIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ProductIntegrationTests(WebApplicationFactory<Program> factory)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__CatalogDbConnection")
            ?? "Server=localhost,1433;Database=CatalogTestDb;User Id=sa;Password=Narjess123@;TrustServerCertificate=True;";

        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d =>
                    d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null) services.Remove(descriptor);

                services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlServer(connectionString));
            });
        });
    }

    [Fact]
    public async Task AddProduct_And_VerifyPersistenceInRealDatabase()
    {
        var client = _factory.CreateClient();
        var uniqueName = "Serveur-Rack-" + Guid.NewGuid().ToString().Substring(0, 6);
        var product = new Product { Name = uniqueName, Price = 1299.99m };

        var postResponse = await client.PostAsJsonAsync("/api/products", product);
        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var persisted = await db.Products.FirstOrDefaultAsync(p => p.Name == uniqueName);

        Assert.NotNull(persisted);
        Assert.Equal(1299.99m, persisted.Price);
    }
}