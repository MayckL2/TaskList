using TaskList.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TaskList.Models;
using Microsoft.Extensions.Configuration;
using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using TaskList.Mapping;
using TaskList.Repositories;
using Microsoft.EntityFrameworkCore;
using TaskList.Contexts;
using NSubstitute;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using FluentAssertions;
public class TokenServiceTests
{
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _settings;

    public TokenServiceTests()
    {
        var configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.Test.json", optional: false, reloadOnChange: true)
        .Build();

        var jwtSettings = configuration.GetSection("JwtSettings").Get<JwtSettings>();
        if (jwtSettings is null)
            throw new InvalidOperationException("A seção 'JwtSettings' não foi encontrada no appsettings.json");
        
        _settings = jwtSettings;
        var options = Options.Create(jwtSettings);

        var dbContextOptions = new DbContextOptionsBuilder<TaskContext>();
        dbContextOptions.UseInMemoryDatabase("InMemoryTest");

        var taskContext = new TaskContext(dbContextOptions.Options);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<TaskProfile>();
        }, NullLoggerFactory.Instance);
        var mapper = config.CreateMapper();

        var userLogger = Substitute.For<ILogger<UserRepository>>();
        
        var userManager = Substitute.For<UserManager<User>>(
            Substitute.For<IUserStore<User>>(),
            null, null, null, null, null, null, null, null);
        
        var userRepository = new UserRepository(userManager, taskContext, mapper, userLogger);

        var tokenLogger = Substitute.For<ILogger<TokenService>>();
        
        _tokenService = new TokenService(options, userRepository, tokenLogger);
    }

    [Fact]
    [Trait("Category", "token")]
    public void GenerateToken_WhenValidUser_ShouldReturnNonEmptyToken()
    {
        // Arrange
        var user = new User { Id = 1.ToString(), Email = "mayck@email.com" };
        var roles = new List<string> { "Admin" };

        // Act
        var token = _tokenService.GenerateAccessToken(user, roles);

        // Assert
        token.Should().NotBeNullOrEmpty();
        token.Split('.').Should().HaveCount(3); // JWT tem 3 partes
    }

    [Fact]
    [Trait("Category", "token")]
    public void GenerateToken_ShouldContainUserClaims()
    {
        // Arrange
        var user = new User { Id = 42.ToString(), Email = "mayck@email.com" };
        var roles = new List<string> { "Admin", "Manager" };

        // Act
        var token = _tokenService.GenerateAccessToken(user, roles);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == "42");
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "mayck@email.com");
        jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value)
            .Should().BeEquivalentTo("Admin", "Manager");
    }

    [Fact]
    [Trait("Category", "token")]
    public void GenerateToken_ShouldSetCorrectExpiration()
    {
        // Arrange
        var user = new User { Id = 1.ToString(), Email = "mayck@email.com" };
        var before = DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpirationMinutes);

        // Act
        var token = _tokenService.GenerateAccessToken(user, new List<string>());
        var after = DateTime.UtcNow.AddMinutes(_settings.AccessTokenExpirationMinutes);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        jwt.ValidTo.Should().BeCloseTo(before, TimeSpan.FromSeconds(5));
        jwt.ValidTo.Should().BeCloseTo(after, TimeSpan.FromSeconds(5));
    }

    [Fact]
    [Trait("Category", "token")]
    public void ValidateToken_WhenValidToken_ShouldReturnTrue()
    {
        // Arrange
        var user = new User { Id = 1.ToString(), Email = "mayck@email.com" };
        var token = _tokenService.GenerateAccessToken(user, new List<string> { "User" });

        // Act
        var result = _tokenService.ValidateRefreshTokenAsync(token);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    [Trait("Category", "token")]
    public async Task ValidateToken_WhenExpiredToken_ShouldReturnFalse()
    {
        // Arrange — cria um token já expirado manualmente
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expiredToken = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: new[] { new Claim(JwtRegisteredClaimNames.Sub, "1") },
            expires: DateTime.UtcNow.AddMinutes(-10), // já expirado
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(expiredToken);

        // Act
        var result = await _tokenService.ValidateRefreshTokenAsync(tokenString);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    [Trait("Category", "token")]
    public async Task ValidateToken_WhenInvalidSignature_ShouldReturnFalse()
    {
        // Arrange — token assinado com outra chave
        var wrongKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("outra-chave-completamente-diferente-aqui"));
        var credentials = new SigningCredentials(wrongKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        // Act
        var result = await _tokenService.ValidateRefreshTokenAsync(tokenString);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    [Trait("Category", "token")]
    public async Task ValidateToken_WhenMalformedToken_ShouldReturnFalse()
    {
        // Act
        var result = await _tokenService.ValidateRefreshTokenAsync("isso não é umjwt");

        // Assert
        result.Should().BeNull();
    }
}