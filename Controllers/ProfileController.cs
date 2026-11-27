using System.Security.Claims;
using AutenticacionSegura.Services;
using AutenticacionSegura.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutenticacionSegura.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly IAuthService _authService;

    public ProfileController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var profile = await _authService.GetProfileAsync(userId);
        if (profile == null)
        {
            return NotFound();
        }

        return View(profile);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var profile = await _authService.GetProfileAsync(userId);
            if (profile != null)
            {
                profile.ChangePassword = model;
                return View("Index", profile);
            }
            return RedirectToAction(nameof(Index));
        }

        var (succeeded, errors) = await _authService.ChangePasswordAsync(userId, model);
        if (!succeeded)
        {
            var profile = await _authService.GetProfileAsync(userId);
            if (profile != null)
            {
                profile.ChangePassword = model;
                foreach (var err in errors)
                {
                    ModelState.AddModelError(string.Empty, err);
                }
                return View("Index", profile);
            }
        }

        TempData["SuccessMessage"] = "Tu contraseña se actualizó correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
