using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyFirstWebApp.Data;
using MyFirstWebApp.Models;

namespace MyFirstWebApp.Controllers;

/// <summary>
/// Аутентификация: регистрация, вход и выход. Использует встроенные
/// сервисы ASP.NET Core Identity (<see cref="UserManager{TUser}"/> и
/// <see cref="SignInManager{TUser}"/>).
/// </summary>
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // ------------------------------------------------------------------
    // Регистрация
    // ------------------------------------------------------------------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            DisplayName = string.IsNullOrWhiteSpace(model.DisplayName) ? model.Email : model.DisplayName
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            // Новый пользователь получает минимальные права — роль User.
            await _userManager.AddToRoleAsync(user, IdentityInitializer.UserRole);
            await _signInManager.SignInAsync(user, isPersistent: false);

            TempData["Success"] = $"Добро пожаловать, {user.DisplayName}! Вы зарегистрированы с ролью «{IdentityInitializer.UserRole}».";

            return RedirectToLocal(returnUrl);
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, TranslateIdentityError(error));
        }

        return View(model);
    }

    // ------------------------------------------------------------------
    // Вход и выход
    // ------------------------------------------------------------------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        if (result.Succeeded)
        {
            TempData["Success"] = "Вы успешно вошли в систему.";
            return RedirectToLocal(returnUrl);
        }

        ModelState.AddModelError(string.Empty, "Неверный e-mail или пароль.");

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        TempData["Success"] = "Вы вышли из системы.";

        return RedirectToAction("Index", "Home");
    }

    // ------------------------------------------------------------------
    // Отказ в доступе
    // ------------------------------------------------------------------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Contacts");
    }

    /// <summary>Переводит стандартные сообщения Identity на русский язык.</summary>
    private static string TranslateIdentityError(IdentityError error)
    {
        return error.Code switch
        {
            nameof(IdentityErrorDescriber.DuplicateEmail) or
            nameof(IdentityErrorDescriber.DuplicateUserName) =>
                "Пользователь с таким e-mail уже зарегистрирован.",

            nameof(IdentityErrorDescriber.PasswordTooShort) =>
                "Пароль слишком короткий (минимум 6 символов).",
            nameof(IdentityErrorDescriber.PasswordRequiresDigit) =>
                "Пароль должен содержать хотя бы одну цифру.",
            nameof(IdentityErrorDescriber.PasswordRequiresLower) =>
                "Пароль должен содержать хотя бы одну строчную букву.",
            nameof(IdentityErrorDescriber.PasswordRequiresUpper) =>
                "Пароль должен содержать хотя бы одну заглавную букву.",
            nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) =>
                "Пароль должен содержать хотя бы один специальный символ.",
            nameof(IdentityErrorDescriber.InvalidEmail) or
            nameof(IdentityErrorDescriber.InvalidUserName) =>
                "Некорректный e-mail.",

            _ => error.Description
        };
    }
}
