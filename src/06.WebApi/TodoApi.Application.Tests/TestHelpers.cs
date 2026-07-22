using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TodoApi.Infrastructure.Models;

namespace TodoApi.Application.Tests;

public static class TestHelpers
{
    public static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    public static IConfiguration CreateJwtConfiguration()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "unit-test-secret-key-that-is-long-enough-1234567890",
            ["Jwt:Issuer"] = "TodoApi.Tests",
            ["Jwt:Audience"] = "TodoApi.Tests.Client",
            ["Jwt:ExpiryMinutes"] = "60",
            ["Jwt:RefreshTokenExpiryDays"] = "7"
        };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }
}
