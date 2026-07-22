using Microsoft.EntityFrameworkCore;
using TodoApi.Application.Commands;
using TodoApi.Application.Common;
using TodoApi.Domain.Entities;
using Xunit;

namespace TodoApi.Application.Tests;

public class RefreshTokenCommandHandlerTests
{
    private static async Task<User> RegisterUserAsync(TodoApi.Infrastructure.Models.AppDbContext context, string userName, string email, string password)
    {
        var registerHandler = new RegisterCommandHandler(context);
        await registerHandler.Handle(new RegisterCommand
        {
            Name = userName,
            Email = email,
            Password = password
        }, CancellationToken.None);

        return await context.Users.FirstAsync(u => u.UserName == userName);
    }

    [Fact]
    public async Task Handle_ValidRefreshToken_ReturnsNewAccessAndRefreshToken()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        var user = await RegisterUserAsync(context, "johndoe", "johndoe@example.com", "P@ssw0rd!");

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var loginHandler = new LoginCommandHandler(context, tokenGenerator);
        var loginResponse = await loginHandler.Handle(new LoginCommand
        {
            UserName = "johndoe",
            Password = "P@ssw0rd!"
        }, CancellationToken.None);

        var issuedRefreshToken = loginResponse.AdditionalInfo?.GetType().GetProperty("refreshToken")?.GetValue(loginResponse.AdditionalInfo) as string;
        Assert.False(string.IsNullOrWhiteSpace(issuedRefreshToken));

        var handler = new RefreshTokenCommandHandler(context, tokenGenerator);
        var response = await handler.Handle(new RefreshTokenCommand
        {
            UserId = user.UserId,
            RefreshToken = issuedRefreshToken!
        }, CancellationToken.None);

        Assert.Equal("200", response.ResponseCode);
        Assert.Equal("SUCCESS", response.ResponseMessage);

        var newToken = response.AdditionalInfo?.GetType().GetProperty("token")?.GetValue(response.AdditionalInfo) as string;
        var newRefreshToken = response.AdditionalInfo?.GetType().GetProperty("refreshToken")?.GetValue(response.AdditionalInfo) as string;
        Assert.False(string.IsNullOrWhiteSpace(newToken));
        Assert.False(string.IsNullOrWhiteSpace(newRefreshToken));
        Assert.NotEqual(issuedRefreshToken, newRefreshToken);
    }

    [Fact]
    public async Task Handle_UsedRefreshToken_IsRevokedAndCannotBeReused()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        var user = await RegisterUserAsync(context, "johndoe", "johndoe@example.com", "P@ssw0rd!");

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var loginHandler = new LoginCommandHandler(context, tokenGenerator);
        var loginResponse = await loginHandler.Handle(new LoginCommand
        {
            UserName = "johndoe",
            Password = "P@ssw0rd!"
        }, CancellationToken.None);

        var issuedRefreshToken = loginResponse.AdditionalInfo?.GetType().GetProperty("refreshToken")?.GetValue(loginResponse.AdditionalInfo) as string;

        var handler = new RefreshTokenCommandHandler(context, tokenGenerator);
        await handler.Handle(new RefreshTokenCommand
        {
            UserId = user.UserId,
            RefreshToken = issuedRefreshToken!
        }, CancellationToken.None);

        var reuseResponse = await handler.Handle(new RefreshTokenCommand
        {
            UserId = user.UserId,
            RefreshToken = issuedRefreshToken!
        }, CancellationToken.None);

        Assert.Equal("400", reuseResponse.ResponseCode);
        Assert.Equal("FAILED", reuseResponse.ResponseMessage);
    }

    [Fact]
    public async Task Handle_UnknownRefreshToken_ReturnsFailedResponse()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        var user = await RegisterUserAsync(context, "johndoe", "johndoe@example.com", "P@ssw0rd!");

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var handler = new RefreshTokenCommandHandler(context, tokenGenerator);

        var response = await handler.Handle(new RefreshTokenCommand
        {
            UserId = user.UserId,
            RefreshToken = "not-a-real-token"
        }, CancellationToken.None);

        Assert.Equal("400", response.ResponseCode);
        Assert.Equal("FAILED", response.ResponseMessage);
    }

    [Fact]
    public async Task Handle_ExpiredRefreshToken_ReturnsFailedResponse()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        var user = await RegisterUserAsync(context, "johndoe", "johndoe@example.com", "P@ssw0rd!");

        var expiredToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.UserId,
            Token = "expired-token",
            ExpiryDate = DateTimeOffset.UtcNow.AddDays(-1),
            IsRevoked = false,
            Created = DateTimeOffset.UtcNow.AddDays(-8)
        };
        context.RefreshTokens.Add(expiredToken);
        await context.SaveChangesAsync(CancellationToken.None);

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var handler = new RefreshTokenCommandHandler(context, tokenGenerator);

        var response = await handler.Handle(new RefreshTokenCommand
        {
            UserId = user.UserId,
            RefreshToken = "expired-token"
        }, CancellationToken.None);

        Assert.Equal("400", response.ResponseCode);
        Assert.Equal("FAILED", response.ResponseMessage);
    }

    [Fact]
    public async Task Handle_RefreshTokenBelongingToDifferentUser_ReturnsFailedResponse()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        var owner = await RegisterUserAsync(context, "johndoe", "johndoe@example.com", "P@ssw0rd!");
        var otherUser = await RegisterUserAsync(context, "janedoe", "janedoe@example.com", "P@ssw0rd!");

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var loginHandler = new LoginCommandHandler(context, tokenGenerator);
        var loginResponse = await loginHandler.Handle(new LoginCommand
        {
            UserName = "johndoe",
            Password = "P@ssw0rd!"
        }, CancellationToken.None);

        var issuedRefreshToken = loginResponse.AdditionalInfo?.GetType().GetProperty("refreshToken")?.GetValue(loginResponse.AdditionalInfo) as string;

        var handler = new RefreshTokenCommandHandler(context, tokenGenerator);
        var response = await handler.Handle(new RefreshTokenCommand
        {
            UserId = otherUser.UserId,
            RefreshToken = issuedRefreshToken!
        }, CancellationToken.None);

        Assert.Equal("400", response.ResponseCode);
        Assert.Equal("FAILED", response.ResponseMessage);
    }
}
