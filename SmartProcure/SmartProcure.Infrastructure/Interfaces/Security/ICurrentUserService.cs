namespace SmartProcure.Infrastructure.Interfaces.Security
{
    public interface ICurrentUserService
    {
        int UserId { get; }
        int TenantId { get; }
        int RoleId { get; }
        string Email { get; }
        string? IpAddress { get; }
    }
}
