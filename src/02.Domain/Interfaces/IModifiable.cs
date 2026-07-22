namespace TodoApi.Domain.Interfaces;

public interface IModifiable
{
    public DateTimeOffset? Modified { get; set; }
    public Guid? ModifiedBy { get; set; }
}
