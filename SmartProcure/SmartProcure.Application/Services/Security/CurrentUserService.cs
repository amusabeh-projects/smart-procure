using Microsoft.AspNetCore.Http;
using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using System.Security.Claims;

namespace SmartProcure.Application.Services.Security
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILocalizationService _localizationService;

        public int UserId { get; }
        public int TenantId { get; }
        public int RoleId { get; }
        public string Email { get; }

        public CurrentUserService(IHttpContextAccessor httpContextAccessor, ILocalizationService localizationService)
        {
            _httpContextAccessor = httpContextAccessor;
            _localizationService = localizationService;

            var user = httpContextAccessor.HttpContext?.User;

            UserId = int.TryParse(user?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

            if (UserId <= 0)
                return;

            Email = user?.FindFirst(ClaimTypes.Email)?.Value;
            TenantId = int.TryParse(user?.FindFirst("TenantId")?.Value, out var tenantId) ? tenantId : 0;
            RoleId = int.TryParse(user?.FindFirst("RoleId")?.Value, out var roleId) ? roleId : 0;
        }

        public string? IpAddress
        {
            get
            {
                var fallbackIp = _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString()
                    ?? _localizationService.GetLocalizedValue(TranslationKeysEnum.UnknownIpAddress);

                return fallbackIp;
            }
        }
    }
}
