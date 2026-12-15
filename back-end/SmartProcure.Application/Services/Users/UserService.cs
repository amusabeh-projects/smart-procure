using SmartProcure.Application.Interfaces.Common;
using SmartProcure.Application.Interfaces.Email;
using SmartProcure.Application.Interfaces.Organizations;
using SmartProcure.Application.Interfaces.Security;
using SmartProcure.Application.Interfaces.Users;
using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.Security;
using SmartProcure.Domain.DTOs.UserDTOs;
using SmartProcure.Domain.Entities;
using SmartProcure.Domain.Enums;
using SmartProcure.Domain.Enums.Lookups;
using SmartProcure.Infrastructure.Interfaces.Common;
using SmartProcure.Infrastructure.Interfaces.Security;
using SmartProcure.Shared.Enums;
using SmartProcure.Shared.Extensions;
using SmartProcure.Shared.Models;
using Mapster;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;

namespace SmartProcure.Application.Services.Users
{
    public class UserService : IUserService
    {
        private const int MinimumPasswordLength = 10;
        private const int MfaTokenMinutes = 5;
        private const int TrialDays = 14;

        private readonly IUnitOfWork _unitOfWork;
        private readonly ILocalizationService _localizationService;
        private readonly JwtSettings _jwtSettings;
        private readonly IPasswordService _passwordService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;
        private readonly IOrganizationService _organizationService;
        private readonly IDataProtector _mfaProtector;

        public UserService(
            IUnitOfWork unitOfWork,
            ILocalizationService localizationService,
            IOptions<JwtSettings> jwtSettings,
            IPasswordService passwordService,
            ICurrentUserService currentUserService,
            IConfiguration configuration,
            IEmailService emailService,
            IOrganizationService organizationService,
            IDataProtectionProvider dataProtectionProvider
            )
        {
            _unitOfWork = unitOfWork;
            _localizationService = localizationService;
            _jwtSettings = jwtSettings.Value;
            _passwordService = passwordService;
            _currentUserService = currentUserService;
            _configuration = configuration;
            _emailService = emailService;
            _organizationService = organizationService;
            _mfaProtector = dataProtectionProvider.CreateProtector("SmartProcure.Mfa");
        }

        #region Authentication
        public async Task<Response<LoginResponseDto>> Login(LoginDto loginDto)
        {
            var email = loginDto.Email.Trim().ToLower();
            var user = await _unitOfWork.UserRepository.GetFirstOrDefaultAsync(
                u => u.Email == email,
                includes: x => x.Include(x => x.Tenant),
                ignoreQueryFilter: true);

            if (user == null || !_passwordService.VerifyPassword(user, user.Password, loginDto.Password))
                return Response<LoginResponseDto>.FailureResponse(
                    _localizationService.GetLocalizedValue(TranslationKeysEnum.InvalidUsernameOrPassword));

            var blocked = CheckCanSignIn(user);
            if (blocked != null)
                return Response<LoginResponseDto>.FailureResponse(blocked);

            // Owners always sign in with a second step (authenticator app).
            if (user.RoleId == (int)RoleEnum.Owner)
            {
                return Response<LoginResponseDto>.SuccessResponse(
                    new LoginResponseDto
                    {
                        RoleId = user.RoleId,
                        TenantId = user.TenantId,
                        RequiresMfa = user.MfaEnabled,
                        RequiresMfaSetup = !user.MfaEnabled,
                        MfaToken = GenerateMfaToken(user)
                    },
                    _localizationService.GetLocalizedValue(user.MfaEnabled ? TranslationKeysEnum.MfaRequired : TranslationKeysEnum.MfaSetupRequired));
            }

            return Response<LoginResponseDto>.SuccessResponse(
                await CompleteSignIn(user),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.SuccessLogin));
        }

        public async Task<Response<LoginResponseDto>> Register(RegisterDto registerDto)
        {
            var email = registerDto.Email.Trim().ToLower();
            var slug = registerDto.Slug.Trim().ToLower();

            if (string.IsNullOrWhiteSpace(registerDto.FullName) || string.IsNullOrWhiteSpace(registerDto.OrganizationName) || !IsValidSlug(slug))
                return Response<LoginResponseDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.RequiredFields));

            if (registerDto.Password.Length < MinimumPasswordLength)
                return Response<LoginResponseDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.WeakPassword));

            if (await _unitOfWork.UserRepository.AnyAsync(x => x.Email == email, ignoreQueryFilter: true))
                return Response<LoginResponseDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.EmailAlreadyExists));

            if (await _unitOfWork.TenantRepository.AnyAsync(x => x.Slug == slug))
                return Response<LoginResponseDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.SlugAlreadyExists));

            var country = await _unitOfWork.CountryRepository.GetByIdAsync(registerDto.CountryId);
            if (country == null || !await _unitOfWork.IndustryRepository.AnyAsync(x => x.Id == registerDto.IndustryId))
                return Response<LoginResponseDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.RequiredFields));

            var language = registerDto.PreferredLanguage == "ar" ? "ar" : "en";

            using var transaction = _unitOfWork.BeginTransaction();
            try
            {
                var tenant = new Tenant
                {
                    Name = registerDto.OrganizationName.Trim(),
                    Slug = slug,
                    Email = email,
                    CountryId = country.Id,
                    CurrencyId = country.CurrencyId,
                    IndustryId = registerDto.IndustryId,
                    DefaultLanguage = language,
                    StatusId = (int)TenantStatusEnum.Trial,
                    SubscriptionPlanId = (int)SubscriptionPlanEnum.FreeTrial,
                    TrialEndsAt = DateTime.UtcNow.AddDays(TrialDays)
                };
                await _unitOfWork.TenantRepository.AddAsync(tenant);
                await _unitOfWork.SaveChangesAsync();

                // Starter data so the organization can raise its first request right away.
                var branch = new Branch { TenantId = tenant.Id, Code = "MAIN", Name = "Main Branch", NameAr = "الفرع الرئيسي", IsActive = true };
                await _unitOfWork.BranchRepository.AddAsync(branch);
                await _unitOfWork.SaveChangesAsync();

                await _unitOfWork.WarehouseRepository.AddAsync(new Warehouse { TenantId = tenant.Id, Code = "MAIN", Name = "Main Warehouse", NameAr = "المستودع الرئيسي", BranchId = branch.Id, IsActive = true });
                await _unitOfWork.ProductCategoryRepository.AddAsync(new ProductCategory { TenantId = tenant.Id, Code = "GENERAL", Name = "General", NameAr = "عام", IsActive = true });
                await _unitOfWork.UnitOfMeasureRepository.AddRangeAsync(new[]
                {
                    new UnitOfMeasure { TenantId = tenant.Id, Code = "PCS", Name = "Piece", NameAr = "حبة", IsActive = true },
                    new UnitOfMeasure { TenantId = tenant.Id, Code = "BOX", Name = "Box", NameAr = "كرتون", IsActive = true },
                    new UnitOfMeasure { TenantId = tenant.Id, Code = "KG", Name = "Kilogram", NameAr = "كيلوغرام", IsActive = true },
                    new UnitOfMeasure { TenantId = tenant.Id, Code = "L", Name = "Liter", NameAr = "لتر", IsActive = true }
                });

                var owner = new User
                {
                    TenantId = tenant.Id,
                    Email = email,
                    FullName = registerDto.FullName.Trim(),
                    RoleId = (int)RoleEnum.Owner,
                    StatusId = (int)UserStatusEnum.Active,
                    BranchId = branch.Id,
                    PreferredLanguage = language
                };
                owner.Password = _passwordService.HashPassword(owner, registerDto.Password);
                await _unitOfWork.UserRepository.AddAsync(owner);
                await _unitOfWork.SaveChangesAsync();

                await transaction.CommitAsync();

                return Response<LoginResponseDto>.SuccessResponse(
                    new LoginResponseDto
                    {
                        RoleId = owner.RoleId,
                        TenantId = tenant.Id,
                        RequiresMfaSetup = true,
                        MfaToken = GenerateMfaToken(owner)
                    },
                    _localizationService.GetLocalizedValue(TranslationKeysEnum.RegisteredSuccessfully));
            }
            catch
            {
                await transaction.RollbackAsync();
                return Response<LoginResponseDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.InputError));
            }
        }

        public async Task<Response<bool>> IsSlugAvailable(string slug)
        {
            slug = (slug ?? string.Empty).Trim().ToLower();
            var available = IsValidSlug(slug) && !await _unitOfWork.TenantRepository.AnyAsync(x => x.Slug == slug);
            return Response<bool>.SuccessResponse(available, _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<MfaSetupDto>> SetupMfa(MfaSetupRequestDto dto)
        {
            var user = await GetUserFromMfaToken(dto.MfaToken);

            if (user == null || user.MfaEnabled)
                return Response<MfaSetupDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.UnauthorizedAccess));

            var secret = TotpHelper.GenerateSecret();
            user.MfaSecret = _mfaProtector.Protect(secret);
            _unitOfWork.UserRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return Response<MfaSetupDto>.SuccessResponse(
                new MfaSetupDto { Secret = secret, OtpAuthUri = TotpHelper.BuildOtpAuthUri("SmartProcure", user.Email, secret) },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<LoginResponseDto>> VerifyMfa(MfaVerifyDto dto)
        {
            var user = await GetUserFromMfaToken(dto.MfaToken);

            if (user == null || string.IsNullOrEmpty(user.MfaSecret))
                return Response<LoginResponseDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.UnauthorizedAccess));

            var blocked = CheckCanSignIn(user);
            if (blocked != null)
                return Response<LoginResponseDto>.FailureResponse(blocked);

            var step = TotpHelper.Verify(_mfaProtector.Unprotect(user.MfaSecret), dto.Code, user.MfaLastTimeStep);
            if (step == null)
                return Response<LoginResponseDto>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.MfaCodeInvalid));

            var firstTime = !user.MfaEnabled;
            user.MfaEnabled = true;
            user.MfaLastTimeStep = step;

            return Response<LoginResponseDto>.SuccessResponse(
                await CompleteSignIn(user),
                _localizationService.GetLocalizedValue(firstTime ? TranslationKeysEnum.MfaEnabled : TranslationKeysEnum.SuccessLogin));
        }
        #endregion

        #region Methods
        public async Task<Response<PagedResponseDTO<UserDTO>>> GetAll(BaseFilter baseFilter)
        {
            var users = await _unitOfWork.UserRepository.GetAllWithPaginationAsync(
                baseFilter.PageNumber,
                baseFilter.PageSize,
                predicate: x =>
                    (string.IsNullOrEmpty(baseFilter.SearchText) ||
                        x.FullName.Contains(baseFilter.SearchText) ||
                        x.Email.Contains(baseFilter.SearchText))
                    && (!baseFilter.RoleId.HasValue || x.RoleId == baseFilter.RoleId)
                    && (!baseFilter.StatusId.HasValue || x.StatusId == baseFilter.StatusId)
                    && (!baseFilter.BranchId.HasValue || x.BranchId == baseFilter.BranchId),

                orderBy: q => q.OrderByDescending(x => x.Id),

                includes: x => x
                    .Include(x => x.Role)
                    .Include(x => x.Status)
                    .Include(x => x.Branch)
                    .Include(x => x.Department)
            );

            var usersDto = users.PagedResult.Adapt<List<UserDTO>>();

            return Response<PagedResponseDTO<UserDTO>>.SuccessResponse(
                new PagedResponseDTO<UserDTO>
                {
                    Records = usersDto,
                    Count = users.TotalCount
                },
                _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<UserDTO>> GetById(int id)
        {
            var user = await _unitOfWork.UserRepository
                .GetByIdAsync(id, includes: x => x
                    .Include(x => x.Role)
                    .Include(x => x.Status)
                    .Include(x => x.Branch)
                    .Include(x => x.Department));

            if (user == null)
                return NotFoundResponse();

            return Response<UserDTO>.SuccessResponse(user.Adapt<UserDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<UserDTO>> Create(UserDTO dto)
        {
            var email = dto.Email.Trim().ToLower();

            if (dto.RoleId == (int)RoleEnum.Owner || !Enum.IsDefined(typeof(RoleEnum), dto.RoleId))
                return Response<UserDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CannotChangeOwner));

            if (string.IsNullOrEmpty(dto.Password) || dto.Password.Length < MinimumPasswordLength)
                return Response<UserDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.WeakPassword));

            if (await _unitOfWork.UserRepository.AnyAsync(x => x.Email == email, ignoreQueryFilter: true))
                return Response<UserDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.EmailAlreadyExists));

            if (!await _organizationService.IsWithinPlanLimit(PlanLimitType.Users))
                return Response<UserDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.PlanLimitReached));

            var entity = dto.Adapt<User>();
            entity.Id = 0;
            entity.Email = email;
            entity.StatusId = (int)UserStatusEnum.Active;
            entity.Password = _passwordService.HashPassword(entity, dto.Password);

            await _unitOfWork.UserRepository.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            await SendCredentialsEmail(entity, dto.Password);

            return Response<UserDTO>.SuccessResponse(
                entity.Adapt<UserDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.AddedSuccessfully));
        }

        public async Task<Response<UserDTO>> Update(UserDTO dto)
        {
            var user = await _unitOfWork.UserRepository.GetByIdAsync(dto.Id);

            if (user == null)
                return NotFoundResponse();

            // The owner keeps the Owner role, and nobody else can be given it here.
            var isOwner = user.RoleId == (int)RoleEnum.Owner;
            if ((isOwner && dto.RoleId != user.RoleId) || (!isOwner && dto.RoleId == (int)RoleEnum.Owner)
                || (isOwner && _currentUserService.RoleId != (int)RoleEnum.Owner) || !Enum.IsDefined(typeof(RoleEnum), dto.RoleId))
                return Response<UserDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CannotChangeOwner));

            if (isOwner && dto.StatusId != (int)UserStatusEnum.Active)
                return Response<UserDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CannotChangeOwner));

            user.FullName = dto.FullName;
            user.Phone = dto.Phone;
            user.RoleId = dto.RoleId;
            user.StatusId = dto.StatusId;
            user.BranchId = dto.BranchId;
            user.DepartmentId = dto.DepartmentId;
            user.PreferredLanguage = dto.PreferredLanguage;

            if (!string.IsNullOrEmpty(dto.Password))
            {
                if (dto.Password.Length < MinimumPasswordLength)
                    return Response<UserDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.WeakPassword));
                user.Password = _passwordService.HashPassword(user, dto.Password);
            }

            _unitOfWork.UserRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return Response<UserDTO>.SuccessResponse(
                user.Adapt<UserDTO>(),
                _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        /// <summary>Users are referenced by documents, so "delete" deactivates the account.</summary>
        public async Task<Response<bool>> Delete(int id)
        {
            var user = await _unitOfWork.UserRepository.GetByIdAsync(id);

            if (user == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            if (user.RoleId == (int)RoleEnum.Owner || user.Id == _currentUserService.UserId)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.CannotChangeOwner));

            user.StatusId = (int)UserStatusEnum.Inactive;
            _unitOfWork.UserRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.DeletedSuccessfully));
        }

        public async Task<Response<ProfileDTO>> GetProfile()
        {
            var user = await _unitOfWork.UserRepository.GetByIdAsync(_currentUserService.UserId, includes: x => x
                .Include(x => x.Role)
                .Include(x => x.Tenant));

            if (user == null)
                return Response<ProfileDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            return Response<ProfileDTO>.SuccessResponse(user.Adapt<ProfileDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.RetrievedSuccessfully));
        }

        public async Task<Response<ProfileDTO>> UpdateProfile(ProfileDTO dto)
        {
            var user = await _unitOfWork.UserRepository.GetByIdAsync(_currentUserService.UserId, includes: x => x
                .Include(x => x.Role)
                .Include(x => x.Tenant));

            if (user == null)
                return Response<ProfileDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            if (string.IsNullOrWhiteSpace(dto.FullName))
                return Response<ProfileDTO>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.RequiredFields));

            user.FullName = dto.FullName.Trim();
            user.Phone = dto.Phone;
            user.PreferredLanguage = dto.PreferredLanguage == "ar" ? "ar" : "en";
            _unitOfWork.UserRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return Response<ProfileDTO>.SuccessResponse(user.Adapt<ProfileDTO>(), _localizationService.GetLocalizedValue(TranslationKeysEnum.UpdatedSuccessfully));
        }

        public async Task<Response<bool>> ChangePassword(ChangePasswordDTO dto)
        {
            var user = await _unitOfWork.UserRepository.GetByIdAsync(_currentUserService.UserId);

            if (user == null)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));

            if (!_passwordService.VerifyPassword(user, user.Password, dto.CurrentPassword))
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.IncorrectOldPassword));

            if (dto.NewPassword.Length < MinimumPasswordLength)
                return Response<bool>.FailureResponse(_localizationService.GetLocalizedValue(TranslationKeysEnum.WeakPassword));

            user.Password = _passwordService.HashPassword(user, dto.NewPassword);
            _unitOfWork.UserRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return Response<bool>.SuccessResponse(true, _localizationService.GetLocalizedValue(TranslationKeysEnum.PasswordChanged));
        }
        #endregion

        #region Helpers
        private string? CheckCanSignIn(User user)
        {
            if (user.StatusId != (int)UserStatusEnum.Active)
                return _localizationService.GetLocalizedValue(TranslationKeysEnum.AccountInactive);

            if (user.Tenant != null && user.Tenant.StatusId == (int)TenantStatusEnum.Suspended)
                return _localizationService.GetLocalizedValue(TranslationKeysEnum.OrganizationSuspended);

            return null;
        }

        private async Task<LoginResponseDto> CompleteSignIn(User user)
        {
            user.LastLoginAt = DateTime.UtcNow;
            _unitOfWork.UserRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();

            return new LoginResponseDto
            {
                Token = GenerateJwtToken(user),
                ExpireDurationInMinutes = _jwtSettings.ApiExpirationInMinutes,
                RoleId = user.RoleId,
                TenantId = user.TenantId,
                IsSetupCompleted = user.Tenant?.IsSetupCompleted ?? false,
                PreferredLanguage = user.PreferredLanguage
            };
        }

        private string GenerateJwtToken(User user)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_jwtSettings.Secret));

            var creds = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var claims = new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Role, ((RoleEnum)user.RoleId).ToString()),
                    new Claim("UserId", user.Id.ToString()),
                    new Claim("RoleId", user.RoleId.ToString()),
                    new Claim("TenantId", user.TenantId.ToString())
                };

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ApiExpirationInMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        /// <summary>A short-lived token for the second sign-in step. Its audience differs, so the API never accepts it.</summary>
        private string GenerateMfaToken(User user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: MfaAudience,
                claims: new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()) },
                expires: DateTime.UtcNow.AddMinutes(MfaTokenMinutes),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private async Task<User?> GetUserFromMfaToken(string mfaToken)
        {
            try
            {
                var principal = new JwtSecurityTokenHandler().ValidateToken(mfaToken, new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = _jwtSettings.Issuer,
                    ValidAudience = MfaAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret)),
                    ClockSkew = TimeSpan.Zero
                }, out _);

                if (!int.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId))
                    return null;

                return await _unitOfWork.UserRepository.GetFirstOrDefaultAsync(
                    x => x.Id == userId,
                    includes: x => x.Include(x => x.Tenant),
                    ignoreQueryFilter: true);
            }
            catch (SecurityTokenException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private string MfaAudience => $"{_jwtSettings.Audience}/mfa";

        private static bool IsValidSlug(string slug)
            => Regex.IsMatch(slug, "^[a-z0-9](?:[a-z0-9-]{1,61}[a-z0-9])$");

        private async Task SendCredentialsEmail(User user, string password)
        {
            try
            {
                var tenant = await _unitOfWork.TenantRepository.GetByIdAsync(user.TenantId);
                var values = new Dictionary<string, string>
                {
                    { "FullName", user.FullName },
                    { "Email", user.Email },
                    { "Password", password },
                    { "OrganizationName", tenant?.Name ?? string.Empty },
                    { "LoginUrl", $"{_configuration[ConfigurationKeysEnum.ClientUrl]}/login" }
                };

                var subject = EmailTemplateHelper.ReplacePlaceholders(_configuration["EmailContext:User:Created:Subject"], values);
                var body = EmailTemplateHelper.ReplacePlaceholders(_configuration["EmailContext:User:Created:Body"], values);
                await _emailService.SendAsync(user.Email, subject, body);
            }
            catch
            {
                // The account exists either way; the admin can share the password directly if mail is down.
            }
        }

        private Response<UserDTO> NotFoundResponse()
        {
            return Response<UserDTO>.FailureResponse(
                _localizationService.GetLocalizedValue(TranslationKeysEnum.NotFound));
        }
        #endregion
    }
}
