namespace SmartProcure.Domain.Entities.Lookup
{
    public class SubscriptionPlan
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public int MaxUsers { get; set; }
        public int MaxBranches { get; set; }
        public int MaxWarehouses { get; set; }
    }
}
