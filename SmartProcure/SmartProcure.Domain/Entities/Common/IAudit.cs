namespace SmartProcure.Domain.Entities.Common
{
    public interface IAudit
    {
        public int CreatedBy { get; set; }
        public DateTimeOffset CreatedDate { get; set; }
        public int? LastModifiedBy { get; set; }
        public DateTimeOffset? LastModifiedDate { get; set; }
    }
}
