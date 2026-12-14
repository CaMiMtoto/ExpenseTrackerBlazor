using ExpenseTrackerServerApp.Data;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ExpenseTrackerServerApp.Services;

public class Access(AuthenticationStateProvider state, IServiceScopeFactory scopes)
{
    public const string Transactions = "Manage transactions", Categories = "Manage categories", Review = "Review transactions";
    public static readonly string[] Permissions = [Transactions, Categories, Review];

    public static bool Can(ClaimsPrincipal user, string permission) =>
        user.IsInRole(SystemRoles.Admin) || user.HasClaim("permission",permission);

    public async Task<string> RequireAsync(string? permission = null)
    {
        var principal = (await state.GetAuthenticationStateAsync()).User;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var stamp = principal.FindFirstValue("AspNet.Identity.SecurityStamp");
        var valid = await db.Users.AnyAsync(u => u.Id == id && !u.Disabled && u.SecurityStamp == stamp);
        if (!valid || (permission != null && !Can(principal,permission)))
            throw new ArgumentException("Access denied. Sign in again or contact your administrator.");
        return id!;
    }
}


