using System.ComponentModel.DataAnnotations;
using TodoApi.Domain.Abstracts;

namespace TodoApi.Domain.Entities;

public class RefreshToken : AuditableEntity
{
    [Key]
    public Guid Id { get; set; }
    [Required]
    public string Token { get; set; } = default!;
    [Required]
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public DateTimeOffset ExpiryDate { get; set; }
    public bool IsRevoked { get; set; }
}
