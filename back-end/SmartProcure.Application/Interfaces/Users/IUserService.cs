using SmartProcure.Application.Shared;
using SmartProcure.Domain.Common;
using SmartProcure.Domain.DTOs.Common;
using SmartProcure.Domain.DTOs.Security;
using SmartProcure.Domain.DTOs.UserDTOs;

namespace SmartProcure.Application.Interfaces.Users
{
    public interface IUserService
    {
        Task<Response<LoginResponseDto>> Login(LoginDto loginDto);
        Task<Response<LoginResponseDto>> Register(RegisterDto registerDto);
        Task<Response<MfaSetupDto>> SetupMfa(MfaSetupRequestDto dto);
        Task<Response<LoginResponseDto>> VerifyMfa(MfaVerifyDto dto);
        Task<Response<bool>> IsSlugAvailable(string slug);
        Task<Response<UserDTO>> GetById(int id);
        Task<Response<PagedResponseDTO<UserDTO>>> GetAll(BaseFilter baseFilter);
        Task<Response<UserDTO>> Create(UserDTO dto);
        Task<Response<UserDTO>> Update(UserDTO dto);
        Task<Response<bool>> Delete(int id);
        Task<Response<ProfileDTO>> GetProfile();
        Task<Response<ProfileDTO>> UpdateProfile(ProfileDTO dto);
        Task<Response<bool>> ChangePassword(ChangePasswordDTO dto);
    }
}
