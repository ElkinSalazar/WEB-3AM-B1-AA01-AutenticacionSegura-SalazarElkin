using System.Text;
using AutenticacionSegura.Models;
using AutenticacionSegura.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace AutenticacionSegura.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IEmailService _emailService;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        RoleManager<IdentityRole> roleManager,
        IEmailService emailService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
        _emailService = emailService;
    }

    public async Task<(bool Succeeded, IEnumerable<string> Errors)> RegisterClientAsync(RegisterViewModel model)
    {
        var existing = await _userManager.FindByEmailAsync(model.Email);
        if (existing != null)
        {
            return (false, ["Ya existe una cuenta registrada con ese correo electrónico."]);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            FullName = model.FullName.Trim(),
            IsActive = true,
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            return (false, createResult.Errors.Select(e => e.Description));
        }

        if (!await _roleManager.RoleExistsAsync("Cliente"))
        {
            await _roleManager.CreateAsync(new IdentityRole("Cliente"));
        }

        await _userManager.AddToRoleAsync(user, "Cliente");
        return (true, []);
    }

    public async Task<(bool Succeeded, bool IsLockedOut, string ErrorMessage)> LoginAsync(LoginViewModel model)
    {
        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            return (false, false, "Credenciales inválidas.");
        }

        if (!user.IsActive)
        {
            return (false, false, "Credenciales inválidas o cuenta no disponible.");
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName!,
            model.Password,
            isPersistent: model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return (true, false, string.Empty);
        }

        if (result.IsLockedOut)
        {
            return (false, true, "La cuenta ha sido bloqueada temporalmente por múltiples intentos fallidos.");
        }

        return (false, false, "Credenciales inválidas.");
    }

    public async Task LogoutAsync()
    {
        await _signInManager.SignOutAsync();
    }

    public async Task SendPasswordResetEmailAsync(string email, Func<string, string, string?> resetLinkFactory)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user == null || !user.IsActive)
        {
            return;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = resetLinkFactory(user.Id, token);
        if (string.IsNullOrWhiteSpace(link))
        {
            return;
        }

        var safeName = System.Net.WebUtility.HtmlEncode(user.FullName);
        var html = "<div style=\"font-family: Arial, sans-serif; line-height: 1.5;\">"
            + "<h2>Recuperación de contraseña</h2>"
            + $"<p>Hola <strong>{safeName}</strong>,</p>"
            + "<p>Recibimos una solicitud para restablecer tu contraseña. Haz clic en el siguiente enlace (tiene vigencia limitada):</p>"
            + $"<p><a href=\"{link}\">Restablecer contraseña</a></p>"
            + "<p>Si no solicitaste este cambio, puedes ignorar este correo.</p>"
            + "</div>";

        await _emailService.SendEmailAsync(user.Email!, "Recuperación de contraseña - Mantenimiento Automotriz", html);
    }

    public async Task<(bool Succeeded, IEnumerable<string> Errors)> ResetPasswordAsync(ResetPasswordViewModel model)
    {
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null)
        {
            return (false, ["Solicitud de restablecimiento inválida o expirada."]);
        }

        string decodedToken;
        try
        {
            var tokenBytes = WebEncoders.Base64UrlDecode(model.Token);
            decodedToken = Encoding.UTF8.GetString(tokenBytes);
        }
        catch
        {
            return (false, ["El enlace de recuperación no es válido o está corrupto."]);
        }

        var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.Password);
        if (!result.Succeeded)
        {
            return (false, result.Errors.Select(e => e.Description));
        }

        await _userManager.UpdateSecurityStampAsync(user);
        return (true, []);
    }

    public async Task<ProfileViewModel?> GetProfileAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return new ProfileViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            IsActive = user.IsActive,
            Roles = roles
        };
    }

    public async Task<(bool Succeeded, IEnumerable<string> Errors)> ChangePasswordAsync(string userId, ChangePasswordViewModel model)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return (false, ["Usuario no encontrado."]);
        }

        var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            return (false, result.Errors.Select(e => e.Description));
        }

        await _signInManager.RefreshSignInAsync(user);
        return (true, []);
    }

    public async Task<List<UserManagementItemViewModel>> GetAllUsersAsync()
    {
        var users = await _userManager.Users.OrderBy(u => u.FullName).ToListAsync();
        var result = new List<UserManagementItemViewModel>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserManagementItemViewModel
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                IsActive = user.IsActive,
                Role = roles.FirstOrDefault() ?? "Cliente"
            });
        }

        return result;
    }

    public async Task<(bool Succeeded, string ErrorMessage)> UpdateUserRoleAndStatusAsync(
        string targetUserId,
        string newRole,
        bool isActive,
        string actingUserId)
    {
        if (newRole is not ("Cliente" or "Administrador"))
        {
            return (false, "Rol no válido.");
        }

        var targetUser = await _userManager.FindByIdAsync(targetUserId);
        if (targetUser == null)
        {
            return (false, "Usuario no encontrado.");
        }

        var currentRoles = await _userManager.GetRolesAsync(targetUser);
        var wasAdmin = currentRoles.Contains("Administrador");

        if (wasAdmin && (!isActive || newRole != "Administrador"))
        {
            var allAdmins = await _userManager.GetUsersInRoleAsync("Administrador");
            var activeAdminsCount = allAdmins.Count(a => a.IsActive && a.Id != targetUser.Id);
            if (activeAdminsCount == 0)
            {
                return (false, "No se puede deshabilitar o quitar el rol al último administrador activo.");
            }
        }

        targetUser.IsActive = isActive;
        var updateResult = await _userManager.UpdateAsync(targetUser);
        if (!updateResult.Succeeded)
        {
            return (false, "No se pudo actualizar el estado del usuario.");
        }

        if (currentRoles.Any())
        {
            await _userManager.RemoveFromRolesAsync(targetUser, currentRoles);
        }

        await _userManager.AddToRoleAsync(targetUser, newRole);
        await _userManager.UpdateSecurityStampAsync(targetUser);

        return (true, "Usuario actualizado correctamente.");
    }
}