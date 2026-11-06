using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Hubs;
using Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// SignalR — механизм двустороннего обмена между клиентом и сервером.
builder.Services.AddSignalR();

// Сведения о занятых местах игроков (в памяти).
builder.Services.AddSingleton<GameRegistry>();

// Регистрируем контекст EF Core поверх SQLite.
var connectionString = ResolveSqliteConnectionString(
    builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=App_Data/tictactoe.db",
    builder.Environment.ContentRootPath);

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

// Клиентское приложение работает на другом порту, поэтому разрешаем CORS.
// AllowCredentials обязателен: клиент SignalR по умолчанию отправляет запросы с учётными данными.
builder.Services.AddCors(options =>
{
    options.AddPolicy("client", policy => policy
        .WithOrigins("http://localhost:5211")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

var app = builder.Build();

// Создаём базу данных и схему при первом запуске.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseCors("client");

app.MapControllers();
app.MapHub<GameHub>("/hubs/game");

app.Run();

// Приводит путь к файлу БД к абсолютному и гарантирует существование каталога.
static string ResolveSqliteConnectionString(string connectionString, string contentRoot)
{
    var builder = new SqliteConnectionStringBuilder(connectionString);

    if (!string.IsNullOrWhiteSpace(builder.DataSource) && !Path.IsPathRooted(builder.DataSource))
    {
        builder.DataSource = Path.Combine(contentRoot, builder.DataSource);
    }

    var directory = Path.GetDirectoryName(builder.DataSource);
    if (!string.IsNullOrWhiteSpace(directory))
    {
        Directory.CreateDirectory(directory);
    }

    return builder.ConnectionString;
}
