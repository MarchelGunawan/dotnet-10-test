using System.ComponentModel.DataAnnotations;
using TodoApi.Domain.Abstracts;

namespace TodoApi.Domain.Entities;

public class User : AuditableEntity
{
    [Key]
    public Guid UserId { get; set; }
    [Required]
    [MaxLength(1000)]
    public string UserName { get; set; } = default!;
    [Required]
    [MaxLength(1000)]
    public string Email { get; set; } = default!;
    [Required]
    public string Password { get; set; } = default!;
}