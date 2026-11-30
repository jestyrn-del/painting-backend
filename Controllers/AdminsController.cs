using Engineering_backend.Models.Admins;
using Engineering_backend.Models.Entities;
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

    public AdminsController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    // GET: api/users
    [HttpGet]
    public async Task<IActionResult> GetAdmins()
    {
        var admins = await _userManager.GetUsersInRoleAsync("Admin");
        var superAdmins = await _userManager.GetUsersInRoleAsync("SuperAdmin");

        var users = admins
            .Concat(superAdmins)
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
                Role = string.Join(", ", roles),
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LastLogin = user.LastLogin
            });
        }

        return Ok(response);
    }
}