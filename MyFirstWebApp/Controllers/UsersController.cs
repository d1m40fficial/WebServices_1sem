using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MyFirstWebApp.Data;
using MyFirstWebApp.Models;

namespace MyFirstWebApp.Controllers;

/// <summary>
/// Управление пользователями и их ролями.
/// Доступен только пользователям с ролью «Admin» — это пример ограничения
/// доступа к целому контроллеру по роли.
/// </summary>
[Authorize(Roles = IdentityInitializer.AdminRole)]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    /// <summary>Список всех пользователей с их ролями.</summary>
    public async Task<IActionResult> Index()
    {
        var users = _userManager.Users.OrderBy(u => u.Email).ToList();
        var result = new List<UserWithRolesViewModel>(users.Count);

        foreach (var user in users)
        {
            result.Add(new UserWithRolesViewModel
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                DisplayName = user.DisplayName,
                Roles = (await _userManager.GetRolesAsync(user)).ToList()
            });
        }

        ViewData["AllRoles"] = IdentityInitializer.AllRoles;

        return View(result);
    }

    /// <summary>Изменение роли пользователя.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string id, string role)
    {
        if (!IdentityInitializer.AllRoles.Contains(role))
        {
            TempData["Error"] = "Неизвестная роль.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        // Не даём администратору снять роль с самого себя — иначе можно потерять доступ.
        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "Нельзя изменить собственную роль.";
            return RedirectToAction(nameof(Index));
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }

        await _userManager.AddToRoleAsync(user, role);

        TempData["Success"] = $"Роль пользователя {user.Email} изменена на «{role}».";

        return RedirectToAction(nameof(Index));
    }
}
