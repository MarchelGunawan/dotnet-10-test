using Microsoft.EntityFrameworkCore;
using TodoApi.Application.Commands;
using Xunit;

namespace TodoApi.Application.Tests;

public class RegisterCommandHandlerTests
{
    [Fact]
    public async Task Handle_NewUser_ReturnsSuccessAndPersistsUser()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        var handler = new RegisterCommandHandler(context);

        var command = new RegisterCommand
        {
            Name = "johndoe",
            Email = "johndoe@example.com",
            Password = "P@ssw0rd!"
        };

        var response = await handler.Handle(command, CancellationToken.None);

        Assert.Equal("200", response.ResponseCode);
        Assert.Equal("SUCCESS", response.ResponseMessage);

        var savedUser = await context.Users.SingleAsync(u => u.UserName == "johndoe");
        Assert.Equal("johndoe@example.com", savedUser.Email);
        Assert.NotEqual("P@ssw0rd!", savedUser.Password);
    }

    [Fact]
    public async Task Handle_DuplicateUserName_ReturnsFailedResponse()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        var handler = new RegisterCommandHandler(context);

        await handler.Handle(new RegisterCommand
        {
            Name = "johndoe",
            Email = "first@example.com",
            Password = "P@ssw0rd!"
        }, CancellationToken.None);

        var response = await handler.Handle(new RegisterCommand
        {
            Name = "johndoe",
            Email = "second@example.com",
            Password = "AnotherP@ss1"
        }, CancellationToken.None);

        Assert.Equal("400", response.ResponseCode);
        Assert.Equal("FAILED", response.ResponseMessage);
        Assert.Equal(1, await context.Users.CountAsync());
    }

    [Fact]
    public async Task Handle_DuplicateEmail_ReturnsFailedResponse()
    {
        using var context = TestHelpers.CreateInMemoryDbContext();
        var handler = new RegisterCommandHandler(context);

        await handler.Handle(new RegisterCommand
        {
            Name = "johndoe",
            Email = "shared@example.com",
            Password = "P@ssw0rd!"
        }, CancellationToken.None);

        var response = await handler.Handle(new RegisterCommand
        {
            Name = "janedoe",
            Email = "shared@example.com",
            Password = "AnotherP@ss1"
        }, CancellationToken.None);

        Assert.Equal("400", response.ResponseCode);
        Assert.Equal("FAILED", response.ResponseMessage);
        Assert.Equal(1, await context.Users.CountAsync());
    }
}
