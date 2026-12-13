using Engineering_backend.Models.Entities;
using Microsoft.AspNetCore.Identity;

namespace Engineering_backend.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<ApplicationRole>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        // Создаём системные роли
        string[] roles = ["Admin", "SuperAdmin"];

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var role = new ApplicationRole
                {
                    Name = roleName,
                    Description = roleName == "SuperAdmin"
                        ? "Главный администратор"
                        : "Администратор"
                };

                var result = await roleManager.CreateAsync(role);

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Не удалось создать роль {roleName}: " +
                        string.Join("; ", result.Errors.Select(e => e.Description))
                    );
                }
            }
        }

        // Получаем параметры первого SuperAdmin
        var email = Environment.GetEnvironmentVariable(
            "INITIAL_ADMIN_EMAIL");

        var password = Environment.GetEnvironmentVariable(
            "INITIAL_ADMIN_PASSWORD");

        // Если параметры не заданы, пропускаем создание пользователя
        if (string.IsNullOrWhiteSpace(email) &&
            string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Для создания первого администратора необходимо указать " +
                "INITIAL_ADMIN_EMAIL и INITIAL_ADMIN_PASSWORD."
            );
        }

        // The original owner may have transferred their role.
        if ((await userManager.GetUsersInRoleAsync("SuperAdmin")).Any(u => u.IsActive))
            return;

        var existingUser = await userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            if (!await userManager.IsInRoleAsync(
                existingUser, "SuperAdmin"))
            {
                throw new InvalidOperationException(
                    "Пользователь с INITIAL_ADMIN_EMAIL уже существует, " +
                    "но не имеет роли SuperAdmin. Автоматическое повышение " +
                    "прав запрещено."
                );
            }

            return;
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(
            admin,
            password
        );

        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Не удалось создать первого администратора: " +
                string.Join("; ", createResult.Errors.Select(e => e.Description))
            );
        }

        var roleResult = await userManager.AddToRoleAsync(
            admin,
            "SuperAdmin"
        );

        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Не удалось назначить роль SuperAdmin: " +
                string.Join("; ", roleResult.Errors.Select(e => e.Description))
            );
        }
    }
}
