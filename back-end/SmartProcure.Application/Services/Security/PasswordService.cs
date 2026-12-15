using SmartProcure.Application.Interfaces.Security;
using SmartProcure.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace SmartProcure.Application.Services.Security
{
    public class PasswordService : IPasswordService
    {
        private readonly IPasswordHasher<User> _hasher;

        public PasswordService(IPasswordHasher<User> hasher)
        {
            _hasher = hasher;
        }

        public string HashPassword(User user, string password)
        {
            return _hasher.HashPassword(user, password);
        }

        public bool VerifyPassword(User user, string hash, string password)
        {
            return _hasher.VerifyHashedPassword(user, hash, password)
                   != PasswordVerificationResult.Failed;
        }
    }
}
