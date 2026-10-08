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

    [Fact]
    [Trait("Category", "container")]
    public async Task Get_ApiEndpoint_ReturnsSuccess()
    {
        // Act
        var response = await _client.GetAsync("/api/Health/detailed");

        // Assert
        response.EnsureSuccessStatusCode(); // Verifica se o status é 200 OK
    }
}