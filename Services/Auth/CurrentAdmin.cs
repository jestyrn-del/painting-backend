using Engineering_backend.Data;
using Microsoft.EntityFrameworkCore;

namespace Engineering_backend.Services.Auth;

// Only project fields needed by the cabinet, never Identity password or token data.
internal sealed record CurrentAdmin(Guid Id, string? Email, string? UserName,
    string? DisplayName, DateTime CreatedAt, DateTime? LastLogin, string[] Roles)
{
    public string Name => DisplayName ?? (UserName == Email ? Email?.Split('@')[0] : UserName) ?? string.Empty;

    public static IQueryable<CurrentAdmin> Active(ApplicationDbContext db, Guid? id = null) =>
        from user in db.Users.AsNoTracking()
        where user.IsActive && (!id.HasValue || user.Id == id)
        orderby user.CreatedAt descending
        select new CurrentAdmin(user.Id, user.Email, user.UserName, user.DisplayName,
            user.CreatedAt, user.LastLogin,
            (from membership in db.UserRoles
             join role in db.Roles on membership.RoleId equals role.Id
             where membership.UserId == user.Id
             select role.Name!).ToArray());
}
