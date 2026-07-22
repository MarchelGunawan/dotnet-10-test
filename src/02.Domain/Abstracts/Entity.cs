using TodoApi.Domain.Interfaces;

namespace TodoApi.Domain.Abstracts;

public abstract class Entity : IHasKey, ICreatable
{
    public Guid Id { get; set; }
    public DateTimeOffset Created { get; set; }
    public Guid CreatedBy { get; set; } = default!;
}
