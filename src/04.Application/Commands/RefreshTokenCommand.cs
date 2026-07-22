using MediatR;
using TodoApi.Application.Services.Models;
using TodoApi.Shared.Common;
using System.Net;
using TodoApi.Application.Common;
using TodoApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace TodoApi.Application.Commands;

public class RefreshTokenCommand : IRequest<BaseResponse>
{
    public Guid UserId { get; set; }
    public string RefreshToken { get; set; } = default!;
}
public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, BaseResponse>
{
    private readonly IAppDbContext _context;
    private readonly IJwtTokenGenerator _tokenGenerator;
    public RefreshTokenCommandHandler(IAppDbContext context, IJwtTokenGenerator tokenGenerator)
    {
        _context = context;
        _tokenGenerator = tokenGenerator;
    }
    public async Task<BaseResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var storedToken = await _context.RefreshTokens
                .Where(rt => rt.Token == request.RefreshToken && rt.UserId == request.UserId)
                .FirstOrDefaultAsync();

            if (storedToken != null && !storedToken.IsRevoked && storedToken.ExpiryDate > DateTimeOffset.UtcNow)
            {
                var user = await _context.Users
                    .Where(u => u.UserId == request.UserId)
                    .FirstOrDefaultAsync();

                if (user != null)
                {
                    storedToken.IsRevoked = true;

                    var newRefreshToken = new RefreshToken
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.UserId,
                        Token = _tokenGenerator.GenerateRefreshToken(),
                        ExpiryDate = DateTimeOffset.UtcNow.AddDays(_tokenGenerator.RefreshTokenExpiryDays),
                        IsRevoked = false,
                        Created = DateTimeOffset.UtcNow
                    };

                    _context.RefreshTokens.Add(newRefreshToken);
                    await _context.SaveChangesAsync(cancellationToken);

                    var token = _tokenGenerator.GenerateToken(user);

                    var output = new BaseResponse("200", "SUCCESS", new
                    {
                        message = "Token refreshed successfully",
                        token,
                        refreshToken = newRefreshToken.Token
                    });

                    return output;
                }
            }

            return new BaseResponse("400", "FAILED", new
            {
                message = "Refresh token is invalid, revoked, or expired"
            });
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
