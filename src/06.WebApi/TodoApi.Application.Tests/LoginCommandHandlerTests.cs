using TodoApi.Application.Commands;
using TodoApi.Application.Common;
using Xunit;

namespace TodoApi.Application.Tests;

public class LoginCommandHandlerTests
{
    private static async Task RegisterUserAsync(TodoApi.Infrastructure.Models.AppDbContext context, string userName, string email, string password)
    {
        var registerHandler = new RegisterCommandHandler(context);
        await registerHandler.Handle(new RegisterCommand
        {
            Name = userName,
            Email = email,
            Password = password
        }, CancellationToken.None);
    }

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsSuccessWithJwtToken()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        await RegisterUserAsync(context, "johndoe", "johndoe@example.com", "P@ssw0rd!");

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var handler = new LoginCommandHandler(context, tokenGenerator);

        var response = await handler.Handle(new LoginCommand
        {
            UserName = "johndoe",
            Password = "P@ssw0rd!"
        }, CancellationToken.None);

        Assert.Equal("200", response.ResponseCode);
        Assert.Equal("SUCCESS", response.ResponseMessage);

        var token = response.AdditionalInfo?.GetType().GetProperty("token")?.GetValue(response.AdditionalInfo) as string;
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal(3, token!.Split('.').Length); // header.payload.signature
    }

    [Fact]
    public async Task Handle_ValidCredentials_UsesEmailAsUserName()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        await RegisterUserAsync(context, "johndoe", "johndoe@example.com", "P@ssw0rd!");

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var handler = new LoginCommandHandler(context, tokenGenerator);

        var response = await handler.Handle(new LoginCommand
        {
            UserName = "johndoe@example.com",
            Password = "P@ssw0rd!"
        }, CancellationToken.None);

        Assert.Equal("200", response.ResponseCode);
        Assert.Equal("SUCCESS", response.ResponseMessage);
    }

    [Fact]
    public async Task Handle_WrongPassword_ReturnsFailedResponseWithoutToken()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        await RegisterUserAsync(context, "johndoe", "johndoe@example.com", "P@ssw0rd!");

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var handler = new LoginCommandHandler(context, tokenGenerator);

        var response = await handler.Handle(new LoginCommand
        {
            UserName = "johndoe",
            Password = "wrong-password"
        }, CancellationToken.None);

        Assert.Equal("400", response.ResponseCode);
        Assert.Equal("FAILED", response.ResponseMessage);
    }

    [Fact]
    public async Task Handle_UnknownUser_ReturnsFailedResponse()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();

        var tokenGenerator = new JwtTokenGenerator(TestHelpers.CreateJwtConfiguration());
        var handler = new LoginCommandHandler(context, tokenGenerator);

        var response = await handler.Handle(new LoginCommand
        {
            UserName = "doesnotexist",
            Password = "whatever"
        }, CancellationToken.None);

        Assert.Equal("400", response.ResponseCode);
        Assert.Equal("FAILED", response.ResponseMessage);
    }
}
