using System.ComponentModel.DataAnnotations;

namespace MyFirstWebApp.Models;

/// <summary>Данные формы регистрации.</summary>
public class RegisterViewModel
{
    [Required(ErrorMessage = "Укажите e-mail.")]
    [EmailAddress(ErrorMessage = "Некорректный адрес электронной почты.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "Имя не должно превышать 100 символов.")]
    [Display(Name = "Отображаемое имя")]
    public string? DisplayName { get; set; }

    [Required(ErrorMessage = "Укажите пароль.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Пароль должен быть от 6 до 100 символов.")]
    [DataType(DataType.Password)]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Подтверждение пароля")]
    [Compare(nameof(Password), ErrorMessage = "Пароли не совпадают.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Данные формы входа.</summary>
public class LoginViewModel
{
    [Required(ErrorMessage = "Укажите e-mail.")]
    [EmailAddress(ErrorMessage = "Некорректный адрес электронной почты.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите пароль.")]
    [DataType(DataType.Password)]
    [Display(Name = "Пароль")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Запомнить меня")]
    public bool RememberMe { get; set; }
}

/// <summary>Пользователь вместе с его ролями (для страницы управления, доступной администратору).</summary>
public class UserWithRolesViewModel
{
    public string Id { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}
