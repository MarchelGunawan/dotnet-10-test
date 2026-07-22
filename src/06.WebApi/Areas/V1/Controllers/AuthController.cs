using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoApi.Application.Commands;
using TodoApi.Shared.Common;
using TodoApi.Shared.Common.Request;

namespace TodoApi.WebApi.Areas.V1.Controllers;

public class AuthController(ISender mediator) : ApiControllerBase(mediator)
{
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse>> AuthLogin([FromBody]LoginRequest request)
    {
        var command = await Mediator.Send(new LoginCommand
        {
            UserName = request.user,
            Password = request.password
        });
        return Ok(command);
    }

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse>> Register([FromBody]RegisterRequest request)
    {
        var command = await Mediator.Send(new RegisterCommand
        {
            Name = request.Name,
            Email = request.Email,
            Password = request.Password
        });
        return Ok(command);
    }

    [Authorize]
    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<BaseResponse>> RefreshToken([FromBody]RefreshTokenRequest request)
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(userId, out var parsedUserId))
        {
            return Unauthorized();
        }

        var command = await Mediator.Send(new RefreshTokenCommand
        {
            UserId = parsedUserId,
            RefreshToken = request.RefreshToken
        });
        return Ok(command);
    }
}