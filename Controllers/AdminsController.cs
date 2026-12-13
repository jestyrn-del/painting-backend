using Engineering_backend.Data;
using Microsoft.EntityFrameworkCore;
using Engineering_backend.Models.Admins;
using Engineering_backend.Models.Entities;
using Engineering_backend.Services.Auth;
using Engineering_backend.Services.Email;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Engineering_backend.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "SuperAdmin")]
public class AdminsController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly MagicLinkService _magicLinkService;
    private readonly DevelopmentEmailService _emailService;
    private readonly IConfiguration _configuration;

    public AdminsController(
        UserManager<ApplicationUser> userManager,
        MagicLinkService magicLinkService,
        DevelopmentEmailService emailService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _magicLinkService = magicLinkService;
        _emailService = emailService;
        _configuration = configuration;
    }

    public record LocalAdmin([System.ComponentModel.DataAnnotations.EmailAddress,
        System.ComponentModel.DataAnnotations.Required] string Email,
        [System.ComponentModel.DataAnnotations.Required] string Password, string? DisplayName = null);

    [HttpPost("local")]
    public async Task<IActionResult> CreateLocal(LocalAdmin input, [FromServices] ApplicationDbContext db)
    {
        if (_configuration["Jwt:Issuer"] != "painting-local") return NotFound();
        return await Manage(db, async () =>
        {
            var email = input.Email.Trim();
            var name = input.DisplayName?.Trim();
            if (name is { Length: 0 or > 100 })
                return BadRequest(new { message = "Укажите имя длиной до 100 символов." });
            var user = new ApplicationUser { Email = email, UserName = email, DisplayName = name, EmailConfirmed = true };
            var result = await _userManager.CreateAsync(user, input.Password);
            if (result.Succeeded) result = await _userManager.AddToRoleAsync(user, "Admin");
            return result.Succeeded ? NoContent() :
                BadRequest(new { message = string.Join(" ", result.Errors.Select(e => e.Code switch
                {
                    "DuplicateEmail" or "DuplicateUserName" => "Администратор с такой почтой уже существует.",
                    "InvalidEmail" or "InvalidUserName" => "Укажите корректный адрес электронной почты.",
                    "PasswordTooShort" => "В пароле должно быть не менее 8 символов.",
                    "PasswordRequiresDigit" => "Добавьте в пароль цифру.",
                    "PasswordRequiresLower" => "Добавьте в пароль строчную латинскую букву.",
                    "PasswordRequiresUpper" => "Добавьте в пароль заглавную латинскую букву.",
                    _ => "Не удалось создать администратора. Проверьте данные."
                }).Distinct()) });
        });
    }

    [HttpPost("{id:guid}/transfer")]
    public Task<IActionResult> Transfer(Guid id, [FromServices] ApplicationDbContext db) =>
        Manage(db, async () =>
        {
            var owner = (await _userManager.GetUserAsync(User))!;
            var next = await _userManager.FindByIdAsync(id.ToString());
            if (next?.IsActive != true || next.Id == owner.Id || !next.EmailConfirmed ||
                !await _userManager.HasPasswordAsync(next) || !await _userManager.IsInRoleAsync(next, "Admin"))
                return BadRequest(new { message = "Выберите активного администратора с подтверждённой почтой и паролем." });

            if (!await _userManager.IsInRoleAsync(owner, "Admin") &&
                !(await _userManager.AddToRoleAsync(owner, "Admin")).Succeeded) return Conflict();
            if (!(await _userManager.RemoveFromRoleAsync(owner, "SuperAdmin")).Succeeded ||
                !(await _userManager.AddToRoleAsync(next, "SuperAdmin")).Succeeded) return Conflict();
            return NoContent();
        });

    [HttpDelete("{id:guid}")]
    public Task<IActionResult> Remove(Guid id, [FromServices] ApplicationDbContext db) =>
        Manage(db, async () =>
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user?.IsActive != true || await _userManager.IsInRoleAsync(user, "SuperAdmin") ||
                !await _userManager.IsInRoleAsync(user, "Admin")) return BadRequest();
            user.IsActive = false;
            return (await _userManager.UpdateAsync(user)).Succeeded ? NoContent() : Conflict();
        });

    private Task<IActionResult> Manage(ApplicationDbContext db, Func<Task<IActionResult>> action) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("LOCK TABLE \"AspNetUserRoles\" IN SHARE ROW EXCLUSIVE MODE");
            var actor = await _userManager.GetUserAsync(User);
            if (actor?.IsActive != true || !await _userManager.IsInRoleAsync(actor, "SuperAdmin"))
                return (IActionResult)Forbid();
            var result = await action();
            if (result is NoContentResult) await transaction.CommitAsync();
            return result;
        });

    // GET: api/users
    [HttpGet]
    public async Task<IActionResult> GetAdmins()
    {
        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        var superAdmins = await _userManager.GetUsersInRoleAsync("SuperAdmin");

        var users = admins
            .Concat(superAdmins)
            .Where(user => user.IsActive)
            .DistinctBy(user => user.Id)
            .OrderByDescending(user => user.CreatedAt)
            .ToList();

        var response = new List<AdminResponse>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            response.Add(new AdminResponse
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                Username = user.UserName ?? string.Empty,
                DisplayName = user.GetDisplayName(),
                Role = string.Join(", ", roles),
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LastLogin = user.LastLogin
            });
        }

        return Ok(response);
    }


    // POST: api/users
    [HttpPost]
    public async Task<IActionResult> CreateAdmin(
        [FromBody] CreateAdminRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();

        // Проверяем, существует ли пользователь с таким email.
        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return Conflict(new
            {
                message = "Пользователь с таким email уже существует."
            });
        }

        // Создаём администратора без пароля.
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            UserName = email,
            EmailConfirmed = false,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user);

        if (!createResult.Succeeded)
        {
            return BadRequest(new
            {
                message = "Не удалось создать администратора.",
                errors = createResult.Errors.Select(error => error.Description)
            });
        }

        // Назначаем роль Admin.
        var roleResult = await _userManager.AddToRoleAsync(user, "Admin");

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            return BadRequest(new
            {
                message = "Не удалось назначить роль администратора.",
                errors = roleResult.Errors.Select(error => error.Description)
            });
        }

        // Создаём одноразовую ссылку.
        var token = await _magicLinkService.CreateAsync(
            user,
            Guid.Parse(_userManager.GetUserId(User)!));

        var baseUrl = _configuration["Frontend:BaseUrl"]?.TrimEnd('/');

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return StatusCode(500, new
            {
                message = "Не настроен адрес frontend."
            });
        }

        var loginUrl =
            $"{baseUrl}/admin/login?token={Uri.EscapeDataString(token)}";

        try
        {
            await _emailService.SendAdminLoginLinkAsync(
                email,
                loginUrl,
                cancellationToken);
        }
        catch (Exception)
        {
            return StatusCode(502, new
            {
                message = "Администратор создан, но отправить письмо не удалось."
            });
        }

        return CreatedAtAction(
            nameof(GetAdmins),
            new
            {
                userId = user.Id
            },
            new
            {
                message = "Администратор создан. Ссылка для входа отправлена на email.",
                userId = user.Id,
                email = user.Email
            });
    }


    // POST: api/users/{user_id}/resend-invitation
    [HttpPost("{userId:guid}/resend-invitation")]
    public async Task<IActionResult> ResendInvitation(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());

        if (user is null)
        {
            return NotFound(new
            {
                message = "Администратор не найден."
            });
        }

        var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
        var isSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");

        if (!isAdmin && !isSuperAdmin)
        {
            return BadRequest(new
            {
                message = "Пользователь не является администратором."
            });
        }

        if (!user.IsActive)
        {
            return BadRequest(new
            {
                message = "Нельзя отправить приглашение неактивному администратору."
            });
        }

        if (user.EmailConfirmed)
        {
            return BadRequest(new
            {
                message = "Email уже подтверждён. Повторное приглашение не требуется."
            });
        }

        var token = await _magicLinkService.CreateAsync(
            user,
            Guid.Parse(_userManager.GetUserId(User)!));

        var baseUrl = _configuration["Frontend:BaseUrl"]?.TrimEnd('/');

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return StatusCode(500, new
            {
                message = "Не настроен адрес frontend."
            });
        }

        var loginUrl =
            $"{baseUrl}/admin/login?token={Uri.EscapeDataString(token)}";

        try
        {
            await _emailService.SendAdminLoginLinkAsync(
                user.Email!,
                loginUrl,
                cancellationToken);
        }
        catch (Exception)
        {
            return StatusCode(502, new
            {
                message = "Не удалось отправить письмо с приглашением."
            });
        }

        return Ok(new
        {
            message = "Новое приглашение отправлено.",
            userId = user.Id,
            email = user.Email
        });
    }
}