using MediatR;
using TodoApi.Application.Services.Models;
using TodoApi.Shared.Common;
using TodoApi.Domain.Entities;
using System.Net;
using TodoApi.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace TodoApi.Application.Commands;

public class RegisterCommand : IRequest<BaseResponse>
{
    public string Name { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;
}
public class RegisterCommandHandler : IRequestHandler<RegisterCommand, BaseResponse>
{
    private readonly IAppDbContext _context;
    public RegisterCommandHandler(IAppDbContext context)
    {
        _context = context;
    }
    public async Task<BaseResponse> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var hasher = new PasswordHasher();

            var exist = await _context.Users.AnyAsync(u => u.UserName == request.Name || u.Email == request.Email);

            if (!exist)
            {
                var user = new User
                {
                    UserName = request.Name,
                    Email = request.Email,
                    Password = hasher.HashPassword(request.Password),
                    CreatedBy = Guid.Empty,
                    Created = DateTime.Now
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync(cancellationToken);

                var output = new BaseResponse("200", "SUCCESS", new
                {
                    message = "Register successfully!"
                });
                return output;
            }
            else
            {
                var output = new BaseResponse("400", "FAILED", new
                {
                    message = "Username or email is existed, please use another username or email."
                });
                return output;
            }
            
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