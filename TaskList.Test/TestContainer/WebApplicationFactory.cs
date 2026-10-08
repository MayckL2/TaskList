using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;
using Microsoft.EntityFrameworkCore;
using TaskList.Contexts;
using Testcontainers.MsSql;

// 1. Crie uma classe que herda de WebApplicationFactory e implementa IAsyncLifetime
public class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // 2. Declare o container que será usado
    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest") // Imagem do SQL Server
        .WithPassword("SenhaTaskList@123")
        .Build();

    // 3. Inicie o container antes dos testes
    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
    }

    // 4. Sobrescreva a configuração para usar o container
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, configBuilder) =>
        {
            // Substitui a connection string da aplicação pela do container
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _dbContainer.GetConnectionString()
            });
        });
    }

    // 5. Descarte o container após os testes
    public new async Task DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
    }
}