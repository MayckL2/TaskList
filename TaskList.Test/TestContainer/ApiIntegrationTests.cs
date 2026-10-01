using Microsoft.Extensions.DependencyInjection;
using Xunit;
using TaskList.Contexts;
using Microsoft.EntityFrameworkCore;

public class ApiIntegrationTests : IClassFixture<IntegrationTestWebAppFactory>
{
    private readonly IntegrationTestWebAppFactory _factory;
    private readonly HttpClient _client;

    public ApiIntegrationTests(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact(Skip="Only when docker is running")]
    [Trait("Category", "container")]
    public async Task Get_ApiEndpoint_ReturnsSuccess()
    {
        // Arrange: (opcional) Rodar migrações no banco de dados do container
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<TaskContext>();
            await dbContext.Database.MigrateAsync(); // Aplica as migrações
        }

        // Act
        var response = await _client.GetAsync("/api/weatherforecast");

        // Assert
        response.EnsureSuccessStatusCode(); // Verifica se o status é 200 OK
        // ... outras asserções
    }
}