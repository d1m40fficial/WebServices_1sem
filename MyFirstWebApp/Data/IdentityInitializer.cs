using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using MyFirstWebApp.Models;

namespace MyFirstWebApp.Data;

/// <summary>
/// Создаёт схему Identity в общей базе SQLite (если её ещё нет) и наполняет
/// справочник ролей и тестовыми учётными записями.
/// </summary>
public static class IdentityInitializer
{
    /// <summary>Полный доступ: управление пользователями, удаление записей.</summary>
    public const string AdminRole = "Admin";

    /// <summary>Редактирование справочника без права удаления.</summary>
    public const string ManagerRole = "Manager";

    /// <summary>Только просмотр справочника.</summary>
    public const string UserRole = "User";

    /// <summary>Роли, существующие в системе.</summary>
    public static readonly string[] AllRoles = { AdminRole, ManagerRole, UserRole };

    /// <summary>Тестовые учётные записи (используются для проверки авторизации).</summary>
    public static readonly (string Email, string Password, string DisplayName, string Role)[] SeedUsers =
    {
        ("admin@example.com",   "Admin123!",   "Администратор", AdminRole),
        ("manager@example.com", "Manager123!", "Менеджер",      ManagerRole),
        ("user@example.com",    "User123!",    "Пользователь",  UserRole)
    };

    /// <summary>Создаёт таблицы Identity, роли и тестовых пользователей.</summary>
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<AppIdentityDbContext>();

        await EnsureSchemaAsync(context);

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in AllRoles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        foreach (var (email, password, displayName, role) in SeedUsers)
        {
            await EnsureUserAsync(userManager, email, password, displayName, role);
        }
    }

    /// <summary>
    /// Таблицы Identity создаются средствами EF Core, но только если их ещё нет:
    /// база данных уже существует, так как в ней лежат таблицы справочника контактов.
    /// </summary>
    private static async Task EnsureSchemaAsync(AppIdentityDbContext context)
    {
        var connection = context.Database.GetDbConnection();

        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'AspNetUsers';";

        var exists = Convert.ToInt64(await command.ExecuteScalarAsync()) > 0;

        if (exists)
        {
            return;
        }

        var creator = context.Database.GetService<IRelationalDatabaseCreator>();
        await creator.CreateTablesAsync();
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string displayName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = displayName
            };

            var created = await userManager.CreateAsync(user, password);

            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Не удалось создать пользователя {email}: " +
                    string.Join("; ", created.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }
}
