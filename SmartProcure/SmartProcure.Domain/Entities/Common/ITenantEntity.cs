namespace SmartProcure.Domain.Entities.Common
{
    /// <summary>
    /// A row that belongs to one organization (tenant). ApplicationDbContext filters every query by the
    /// signed-in user's TenantId and stamps it on insert, so services never set or filter it by hand.
    /// </summary>
    public interface ITenantEntity
    {
        public int TenantId { get; set; }
    }
}
