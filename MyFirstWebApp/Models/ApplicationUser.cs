using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MyFirstWebApp.Models;

/// <summary>
/// Пользователь приложения. Расширяет стандартный <see cref="IdentityUser"/>
/// дополнительным отображаемым именем.
/// </summary>
public class ApplicationUser : IdentityUser
{
    [PersonalData]
    [StringLength(100)]
    [Display(Name = "Отображаемое имя")]
    public string? DisplayName { get; set; }
}
