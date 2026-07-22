using TodoApi.Domain.Interfaces;

namespace TodoApi.Domain.Abstracts
{
    public abstract class AuditableEntity
    {
        public Guid? CreatedBy {  get; set; }
        public DateTimeOffset Created {  get; set; }
        public DateTimeOffset? Modified { get; set; }
        public Guid? ModifiedBy { get; set; }
    }
}
