using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MyFirstWebApp.Models;

namespace MyFirstWebApp.Data;

/// <summary>
/// Контекст EF Core для встроенной системы Identity: хранит пользователей, роли
/// и связи между ними в той же базе данных SQLite, что и данные приложения.
/// </summary>
public class AppIdentityDbContext : IdentityDbContext<ApplicationUser>
{
    public AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options)
        : base(options)
    {
    }
}
