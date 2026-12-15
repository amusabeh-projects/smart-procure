using SmartProcure.Domain.Entities.Common;

namespace SmartProcure.Domain.Entities
{
    public class Role : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string NameAr { get; set; } = string.Empty;
        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
