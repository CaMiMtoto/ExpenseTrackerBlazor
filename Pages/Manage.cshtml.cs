using Microsoft.EntityFrameworkCore;
using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using static ExpenseTrackerServerApp.Data.AppDbContext;

namespace ExpenseTrackerServerApp.Pages;

[Authorize(Roles=SystemRoles.Admin)]
public class ManageModel(AppDbContext db, UserManager<Member> users, RoleManager<IdentityRole> roles,
    Recovery recovery, ILogger<ManageModel> logger) : PageModel
{
    public IActionResult OnGet() => Redirect("/users");

    public async Task<IActionResult> OnPostAsync(string action, string? id, string? email, string? role,
        string? name, string[] permissions, bool disabled)
    {
        var path = action == "role" ? "/roles" : "/users";
        Member? invite = null;
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (action == "role")
            {
                var item = id == null ? new IdentityRole() :
                    await roles.FindByIdAsync(id) ?? throw new ArgumentException("Role not found.");
                if (item.Name is SystemRoles.Admin or SystemRoles.Viewer) throw new ArgumentException("Built-in roles are fixed.");
                if (string.IsNullOrWhiteSpace(name) || name.Length > 60 || name.Contains(','))
                    throw new ArgumentException("Choose a role name up to 60 characters without commas.");
                var members = id == null ? new List<Member>() : await users.GetUsersInRoleAsync(item.Name!);
                item.Name = name.Trim();
                Check(id == null ? await roles.CreateAsync(item) : await roles.UpdateAsync(item));
                foreach (var claim in await roles.GetClaimsAsync(item))
                    if (claim.Type == "permission") Check(await roles.RemoveClaimAsync(item,claim));
                foreach (var permission in Access.Permissions.Intersect(permissions))
                    Check(await roles.AddClaimAsync(item,new Claim("permission",permission)));
                foreach (var member in members) Check(await users.UpdateSecurityStampAsync(member));
            }
            else if (action is "invite" or "update")
            {
                if (role == null || !await roles.RoleExistsAsync(role)) throw new ArgumentException("Select a role.");
                Member member;
                if (action == "invite")
                {
                    email = email?.Trim();
                    member = new Member { Email = email, UserName = email };
                    Check(await users.CreateAsync(member));
                    invite = member;
                }
                else
                {
                    member = await users.FindByIdAsync(id ?? "") ?? throw new ArgumentException("User not found.");
                    if (member.Id == users.GetUserId(User)) throw new ArgumentException("You cannot change your own access.");
                    var current = await users.GetRolesAsync(member);
                    if (current.Count > 0) Check(await users.RemoveFromRolesAsync(member,current));
                    member.Disabled = disabled;
                    Check(await users.UpdateSecurityStampAsync(member));
                }
                Check(await users.AddToRoleAsync(member,role));
            }
            else return BadRequest();
            await tx.CommitAsync();
        }
        catch (ArgumentException ex) { return Redirect(path+"?error="+Uri.EscapeDataString(ex.Message)); }
        if (invite != null)
        {
            try { await recovery.SendAsync(invite, invitation: true); }
            catch (Exception ex)
            {
                logger.LogError("Invitation delivery failed ({Type})",ex.GetType().Name);
                return Redirect("/users?error=User+created.+Check+mail+settings+then+use+Forgot+password.");
            }
        }
        return Redirect(path+"?saved=true");
    }
}



