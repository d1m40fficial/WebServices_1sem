# Практическая работа №3 — Аутентификация и авторизация по ролям

Развитие веб-приложения «Справочник контактов» (результат **практической работы №1**)
добавлением встроенных сервисов аутентификации и авторизации ASP.NET Core Identity
с хранением пользователей и ролей в СУБД SQLite.

> Работа выполняется в ветке **`ПР3`** репозитория.
> Ссылка: <https://github.com/d1m40fficial/WebServices_1sem/tree/ПР3>

## Содержание

- [Основа работы](#основа-работы)
- [Выполнение критериев оценивания](#выполнение-критериев-оценивания)
- [Архитектура аутентификации](#архитектура-аутентификации)
- [Роли и матрица доступа](#роли-и-матрица-доступа)
- [Страницы и серверная логика](#страницы-и-серверная-логика)
- [Модель данных](#модель-данных)
- [Тестовые учётные записи](#тестовые-учётные-записи)
- [Запуск](#запуск)
- [История коммитов](#история-коммитов)
- [Результаты тестирования](#результаты-тестирования)
- [Выводы](#выводы)

## Основа работы

За основу взято приложение из **ПР1** (ветка `main`): ASP.NET Core MVC (.NET 10),
справочник контактов и групп на SQLite (Dapper + сырой SQL), CRUD-контроллеры
`ContactsController` и `GroupsController`, представления на Bootstrap.

Вся предметная логика и структура базы сохранены без изменений — работа добавляет
**слой безопасности** поверх существующего приложения:

| Что было в ПР1 | Что добавлено в ПР3 |
|----------------|---------------------|
| Открытый доступ ко всем страницам | Анонимный доступ только к главной, входу и регистрации |
| CRUD без ограничений | Права зависят от роли (просмотр / изменение / удаление) |
| Нет понятия пользователя | Пользователи, роли и связи между ними в SQLite |
| Нет аутентификации | Cookie-аутентификация ASP.NET Core Identity |
| Все кнопки видны всем | Кнопки и разделы показываются по роли |

## Выполнение критериев оценивания

| Критерий | Баллы | Где реализовано |
|----------|-------|-----------------|
| Настроены сервисы аутентификации и авторизации | 3 | `Program.cs`: `AddIdentity<ApplicationUser, IdentityRole>()`, `.AddEntityFrameworkStores<AppIdentityDbContext>()`, `.AddDefaultTokenProviders()`, `ConfigureApplicationCookie(...)`, `UseAuthentication()` / `UseAuthorization()` |
| Созданы страницы авторизации и регистрации, настроены серверные методы | 4 | `AccountController`: `Register` (GET/POST), `Login` (GET/POST), `Logout` (POST); представления `Views/Account/*`; серверная валидация и обработка ошибок Identity |
| Представлены компоненты, демонстрирующие ограничение доступа для разных категорий | 3 | Атрибуты `[Authorize]` / `[Authorize(Roles = ...)]` на контроллерах и действиях, страница `AccessDenied`, скрытие кнопок по роли, раздел `/Users` только для Admin |
| Хранение пользователей в СУБД | — | Таблицы Identity в SQLite (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, …) |

## Архитектура аутентификации

```
                 ┌──────────────────────────────┐
   браузер ─────►│  ASP.NET Core Identity       │
                 │  • UserManager / RoleManager │
                 │  • SignInManager             │
                 │  • cookie-аутентификация     │
                 └──────────────┬───────────────┘
                                │ EF Core
                                ▼
                 ┌──────────────────────────────┐
                 │  SQLite  App_Data/contacts.db│
                 │  ┌────────────────────────┐  │
                 │  │ AspNetUsers            │  │
                 │  │ AspNetRoles            │  │
                 │  │ AspNetUserRoles        │  │
                 │  │ …                      │  │
                 │  │ Contacts / ContactGroups│ │
                 │  └────────────────────────┘  │
                 └──────────────────────────────┘
```

Ключевые элементы настройки (`Program.cs`):

```csharp
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<AppIdentityDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});
```

Порядок middleware принципиален:

```csharp
app.UseRouting();
app.UseAuthentication();   // определяет, кто пользователь
app.UseAuthorization();    // проверяет, что ему разрешено
```

Пароли не хранятся в открытом виде — Identity хэширует их (PBKDF2) и хранит только хэш
в поле `PasswordHash`.

## Роли и матрица доступа

В системе три роли:

| Роль | Назначение |
|------|------------|
| **Admin** | Полный доступ: удаление записей, управление пользователями и ролями |
| **Manager** | Просмотр, добавление и редактирование записей (без удаления) |
| **User** | Только просмотр справочника |

| Действие | Аноним | User | Manager | Admin |
|----------|:------:|:----:|:-------:|:-----:|
| Главная страница | ✅ | ✅ | ✅ | ✅ |
| Регистрация / вход | ✅ | — | — | — |
| Просмотр контактов и групп | ❌ | ✅ | ✅ | ✅ |
| Добавление и редактирование | ❌ | ❌ | ✅ | ✅ |
| Удаление записей | ❌ | ❌ | ❌ | ✅ |
| Управление пользователями (`/Users`) | ❌ | ❌ | ❌ | ✅ |

Роли объявлены константами в `Data/IdentityInitializer.cs` и используются в атрибутах:

```csharp
[Authorize]                                                       // любой вошедший
public class ContactsController : Controller

[Authorize(Roles = IdentityInitializer.AdminRole
                 + "," + IdentityInitializer.ManagerRole)]        // Manager или Admin
public async Task<IActionResult> Create() { … }

[Authorize(Roles = IdentityInitializer.AdminRole)]                // только Admin
public async Task<IActionResult> DeleteConfirmed(int id) { … }
```

## Страницы и серверная логика

### `AccountController` — аутентификация

| Метод | Действие | Описание |
|-------|----------|----------|
| GET `/Account/Register` | `Register()` | Форма регистрации |
| POST `/Account/Register` | `Register(model)` | Создаёт пользователя через `UserManager.CreateAsync`, назначает роль **User**, выполняет вход через `SignInManager` |
| GET `/Account/Login` | `Login()` | Форма входа |
| POST `/Account/Login` | `Login(model)` | `SignInManager.PasswordSignInAsync` — проверка пароля и выдача cookie |
| POST `/Account/Logout` | `Logout()` | `SignInManager.SignOutAsync` |
| GET `/Account/AccessDenied` | `AccessDenied()` | Страница «недостаточно прав» |

Особенности реализации:

- все POST-действия защищены `[ValidateAntiForgeryToken]`;
- ошибки Identity (дубликат e-mail, слабый пароль) переводятся на русский язык и
  показываются на форме;
- после входа выполняется безопасный редирект (`Url.IsLocalUrl`) на исходную страницу;
- новый пользователь **всегда** получает роль `User` — повысить роль может только
  администратор.

### `UsersController` — управление ролями (только Admin)

`[Authorize(Roles = "Admin")]` на всём контроллере. Позволяет:

- увидеть список пользователей и их роли;
- изменить роль пользователя (`POST /Users/ChangeRole`);
- защита от снятия роли с самого себя (чтобы администратор не потерял доступ).

### Демонстрация ограничений в интерфейсе

- В навигации раздел **«Пользователи»** виден только роли Admin.
- В списках контактов и групп кнопки появляются по роли:
  - «Просмотр» — всем авторизованным;
  - «Изменить» — Manager и Admin;
  - «Удалить» — только Admin.
- В правом верхнем углу отображается имя пользователя и бейдж его роли.
- Главная страница меняет текст в зависимости от того, вошёл ли пользователь и какая у него роль.

## Модель данных

Пользователи хранятся в той же базе SQLite (`App_Data/contacts.db`), что и данные
справочника. Таблицы создаются EF Core один раз при первом запуске.

**Таблицы Identity:**

`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`,
`AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`.

Связь «многие-ко-многим» между пользователями и ролями реализована через
`AspNetUserRoles`.

**Таблицы приложения (из ПР1, не изменялись):**

```
ContactGroups (1) ──────────< Contacts (∞)
    Id                          Id
    Name (UNIQUE)               FullName, Phone, Email, Position
    Description                 GroupId → ContactGroups(Id) ON DELETE SET NULL
```

**Расширение модели пользователя** (`Models/ApplicationUser.cs`):

```csharp
public class ApplicationUser : IdentityUser
{
    [PersonalData]
    [StringLength(100)]
    [Display(Name = "Отображаемое имя")]
    public string? DisplayName { get; set; }
}
```

## Тестовые учётные записи

Создаются автоматически при первом запуске (`IdentityInitializer`):

| Роль | E-mail | Пароль |
|------|--------|--------|
| Admin | `admin@example.com` | `Admin123!` |
| Manager | `manager@example.com` | `Manager123!` |
| User | `user@example.com` | `User123!` |

Дополнительно можно зарегистрировать нового пользователя через форму регистрации —
он получит роль `User`.

## Запуск

Требуется [.NET SDK 10.0](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/d1m40fficial/WebServices_1sem.git
cd WebServices_1sem
git checkout ПР3

dotnet restore
dotnet run
```

Приложение доступно по адресу **http://localhost:5015**.

Файл базы данных `MyFirstWebApp/App_Data/contacts.db` создаётся автоматически
и не попадает в репозиторий (исключён в `.gitignore`). Чтобы начать с чистого
состояния, достаточно удалить этот файл — при следующем запуске база, роли и
тестовые пользователи создадутся заново.

## История коммитов

Каждый этап работы выделен в отдельный commit (ветка `ПР3`):

| Commit | Сообщение | Содержание |
|--------|-----------|------------|
| `4b59d76` | `PR3: add ASP.NET Core Identity with EF Core over SQLite (user model, roles, schema, test accounts)` | Пакеты Identity, `ApplicationUser`, `AppIdentityDbContext`, схема и сидинг ролей/пользователей, настройка `Program.cs` |
| `e0b8bf1` | `PR3: registration, login and logout pages with server-side validation` | `AccountController`, модели форм, страницы входа и регистрации |
| `2680240` | `PR3: role-based authorization on contacts and groups controllers (view/edit/delete)` | `[Authorize]` и разграничение прав в контроллерах справочника |
| `240add3` | `PR3: admin-only page for managing user roles` | `UsersController` и страница управления ролями |
| `9aa724f` | `PR3: role-dependent UI (layout user block, role buttons, access denied page, home)` | Блок пользователя в layout, кнопки по роли, страница отказа, главная |
| `…` | `PR3: add README report for practical work #3` | Настоящий отчёт |

## Результаты тестирования

Приложение было запущено, работа сервисов аутентификации и авторизации проверена
31 HTTP-сценарием.

| № | Проверка | Результат |
|---|----------|-----------|
| 1 | Аноним: главная страница доступна (`200`) | ✅ |
| 2 | Аноним: `/Contacts` → редирект на `/Account/Login` | ✅ |
| 3 | Аноним: `/Users` → редирект на `/Account/Login` | ✅ |
| 4 | Регистрация нового пользователя выполняется | ✅ |
| 5 | После регистрации пользователь авторизован | ✅ |
| 6 | Зарегистрированному пользователю назначена роль User | ✅ |
| 7–8 | User: `Create` и `Delete` → редирект на `AccessDenied` | ✅ |
| 9–12 | User: кнопок «Добавить/Изменить/Удалить» нет, «Просмотр» есть | ✅ |
| 13 | Manager: вход и бейдж роли | ✅ |
| 14 | Manager: `/Contacts/Create` доступен | ✅ |
| 15–16 | Manager: `Delete` и `/Users` → `AccessDenied` | ✅ |
| 17–19 | Manager: кнопки «Добавить»/«Изменить» есть, «Удалить» нет | ✅ |
| 20 | Admin: вход и бейдж роли | ✅ |
| 21 | Admin: `/Contacts/Delete` доступен | ✅ |
| 22 | Admin: `/Users` доступен | ✅ |
| 23 | Admin: на странице пользователей видны роли | ✅ |
| 24–25 | Admin: смена роли другому пользователю выполняется | ✅ |
| 26–27 | После смены роли пользователь получил права Manager | ✅ |
| 28–29 | Выход из системы и повторный запрет доступа | ✅ |
| 30 | Неверный пароль → сообщение об ошибке на форме | ✅ |
| 31 | Страница `AccessDenied` открывается | ✅ |

## Выводы

В ходе работы были получены следующие навыки:

1. **Настройка встроенных сервисов безопасности** — подключение ASP.NET Core Identity,
   конфигурация политики паролей, хранилища EF Core и cookie-аутентификации.
2. **Хранение пользователей в СУБД** — автоматическое создание таблиц Identity в SQLite,
   хранение пользователей, ролей и связей между ними; хэширование паролей.
3. **Аутентификация** — регистрация, вход, выход, работа с `UserManager` и `SignInManager`,
   обработка ошибок Identity и защита форм от CSRF.
4. **Авторизация по ролям** — атрибуты `[Authorize]` и `[Authorize(Roles = …)]`,
   разграничение прав на уровне контроллера и отдельного действия, страница отказа в доступе.
5. **Динамический интерфейс** — отображение элементов управления и разделов в зависимости
   от роли пользователя (`User.IsInRole`).
6. **Расширение готового приложения** — аккуратное добавление слоя безопасности к
   существующему проекту без переписывания предметной логики.
7. **Тестирование и отладка** — проверка сценариев для всех ролей и анонимного
   пользователя, поиск и устранение проблем (в том числе кодировки при проверке).

Работа показывает, как встроенные средства ASP.NET Core позволяют добавить в
веб-приложение полноценную систему аутентификации и ролевой авторизации,
не затрагивая уже реализованную бизнес-логику.
