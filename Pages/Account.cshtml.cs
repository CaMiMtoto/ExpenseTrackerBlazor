using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;

namespace ExpenseTrackerServerApp.Pages;

[EnableRateLimiting("account")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountModel(UserManager<Member> users, SignInManager<Member> signIn,
    Recovery recovery, Microsoft.Extensions.Options.IOptions<DataProtectionTokenProviderOptions> tokens, ILogger<AccountModel> logger) : PageModel
{
    public string Mode => Request.Path.Value!.TrimEnd('/').ToLowerInvariant();
    public string? FormOrQuery(string key) => Request.HasFormContentType ? Request.Form[key].FirstOrDefault() : Request.Query[key].FirstOrDefault();
    public string Title => Mode switch {
        "/forgot" => "Forgot password?",
        "/reset" => "Set your password",
        "/denied" => "Access restricted",
        _ => "Welcome back"
    };
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public bool Remember { get; set; }
    [TempData] public string? Message { get; set; }

    public async Task<IActionResult> OnPostAsync(string? password, string? confirm, [FromForm] string? id, [FromForm] string? code, [FromForm] string? returnUrl)
    {
        if (Mode == "/reset")
        {
            if (password != confirm || string.IsNullOrEmpty(password)) return Fail("Enter matching passwords.");
            var target = id == null ? null : await users.FindByIdAsync(id);
            if (target != null && !target.Disabled && code != null)
            {
                var result = await users.ResetPasswordAsync(target,code,password);
                if (result.Succeeded)
                {
                    await signIn.SignOutAsync();
                    Message = "Password saved. Sign in with your new password.";
                    return Redirect("/login");
                }
                if (result.Errors.All(e => e.Code.StartsWith("Password")))
                    return Fail(string.Join(" ",result.Errors.Select(e => e.Description)));
            }
            return Fail("This link is invalid or expired. Request a new link.");
        }
        var member = await users.FindByEmailAsync(Email?.Trim() ?? "");
        if (Mode == "/forgot")
        {
            if (member is { Disabled:false })
            {
                try { await recovery.SendAsync(member); }
                catch (Exception ex) { logger.LogError("Password email failed ({Type})",ex.GetType().Name); }
            }
            Message = $"If your account is active, check your inbox for a link valid for {tokens.Value.TokenLifespan.TotalMinutes:g} minutes.";
            return Redirect("/forgot");
        }
        if (member is { Disabled:false } && !string.IsNullOrEmpty(password) &&
            (await signIn.PasswordSignInAsync(member,password,Remember,true)).Succeeded)
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
        return Fail("Unable to sign in. Check your details or try again later.");
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await signIn.SignOutAsync();
        return Redirect("/login");
    }

    IActionResult Fail(string text)
    {
        ModelState.AddModelError("",text);
        return Page();
    }
}



