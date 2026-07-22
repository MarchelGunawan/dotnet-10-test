namespace TodoApi.Domain.Interfaces;

public interface ICreatable
{
    public DateTimeOffset Created { get; set; }
    public Guid CreatedBy { get; set; }
}
