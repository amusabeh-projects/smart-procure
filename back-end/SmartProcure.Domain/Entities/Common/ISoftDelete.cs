namespace SmartProcure.Domain.Entities.Common
{
    public interface ISoftDelete
    {
        public bool IsDeleted { get; set; }
        public int? DeletedBy { get; set; }
        public DateTimeOffset? DeletedDate { get; set; }
    }
}
