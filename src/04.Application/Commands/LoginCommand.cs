using MediatR;
using TodoApi.Application.Services.Models;
using TodoApi.Shared.Common;
using System.Net;
using TodoApi.Application.Common;
using TodoApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace TodoApi.Application.Commands;

public class LoginCommand : IRequest<BaseResponse>
{
    public string UserName { get; set; } = default!;
    public string Password { get; set; } = default!; 
}
public class LoginCommandHandler : IRequestHandler<LoginCommand, BaseResponse>
{
    private readonly IAppDbContext _context;
    private readonly IJwtTokenGenerator _tokenGenerator;
    public LoginCommandHandler(IAppDbContext context, IJwtTokenGenerator tokenGenerator)
    {
        _context = context;
        _tokenGenerator = tokenGenerator;
    }
    public async Task<BaseResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var hasher = new PasswordHasher();

            var user = await _context.Users
                .Where(u => u.UserName == request.UserName || u.Email == request.UserName)
                .FirstOrDefaultAsync();

            if (user != null)
            {
                if (hasher.VerifyPassword(request.Password, user.Password))
                {
                    var token = _tokenGenerator.GenerateToken(user);

                    var refreshToken = new RefreshToken
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.UserId,
                        Token = _tokenGenerator.GenerateRefreshToken(),
                        ExpiryDate = DateTimeOffset.UtcNow.AddDays(_tokenGenerator.RefreshTokenExpiryDays),
                        IsRevoked = false,
                        Created = DateTimeOffset.UtcNow
                    };

                    _context.RefreshTokens.Add(refreshToken);
                    await _context.SaveChangesAsync(cancellationToken);

                    var output = new BaseResponse("200", "SUCCESS", new
                    {
                        message = "Login Successfully",
                        token,
                        refreshToken = refreshToken.Token
                    });

                    return output;
                }
            }
            
            return new BaseResponse("400", "FAILED", new
            {
                message = "Username or password is not matched"
            });;
        }
        catch (WebException ex)
        {
            var output = new BaseResponse("500", "FAILED", new { message = $"{ex.Status}, {ex.Message}" });
            return output;
        }
        catch (Exception ex)
        {
            var output = new BaseResponse("500", "FAILED", new { message = $"{ex.Message}" });
            return output;
        }
    }
}