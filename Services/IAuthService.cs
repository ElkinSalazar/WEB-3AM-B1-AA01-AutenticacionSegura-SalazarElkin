using AutenticacionSegura.ViewModels;

namespace AutenticacionSegura.Services;

public interface IAuthService
{
    Task<(bool Succeeded, IEnumerable<string> Errors)> RegisterClientAsync(RegisterViewModel model);
    Task<(bool Succeeded, bool IsLockedOut, string ErrorMessage)> LoginAsync(LoginViewModel model);
    Task LogoutAsync();
    Task SendPasswordResetEmailAsync(string email, Func<string, string, string?> resetLinkFactory);
    Task<(bool Succeeded, IEnumerable<string> Errors)> ResetPasswordAsync(ResetPasswordViewModel model);
    Task<ProfileViewModel?> GetProfileAsync(string userId);
    Task<(bool Succeeded, IEnumerable<string> Errors)> ChangePasswordAsync(string userId, ChangePasswordViewModel model);
    Task<List<UserManagementItemViewModel>> GetAllUsersAsync();
    Task<(bool Succeeded, string ErrorMessage)> UpdateUserRoleAndStatusAsync(string targetUserId, string newRole, bool isActive, string actingUserId);
}