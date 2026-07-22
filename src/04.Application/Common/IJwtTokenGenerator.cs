using TodoApi.Domain.Entities;

namespace TodoApi.Application.Common;

public interface IJwtTokenGenerator
{
    string GenerateToken(User user);
    string GenerateRefreshToken();
    int RefreshTokenExpiryDays { get; }
}