using SmartProcure.Domain.Entities;

namespace SmartProcure.Application.Interfaces.Security
{
    public interface IPasswordService
    {
        string HashPassword(User user, string password);
        bool VerifyPassword(User user, string hash, string password);
    }
}
