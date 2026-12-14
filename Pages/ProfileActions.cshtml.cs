using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using ExpenseTrackerServerApp.Data;
using ExpenseTrackerServerApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using static ExpenseTrackerServerApp.Data.AppDbContext;

namespace ExpenseTrackerServerApp.Pages;

[Authorize]
[EnableRateLimiting("account")]
public class ProfileActionsModel(AppDbContext db, UserManager<Member> users, SignInManager<Member> signIn,
    AccountMail mail, IOptions<EmailChangeOptions> settings, ILogger<ProfileActionsModel> logger) : PageModel
{
    private EmailChangeOptions Policy => settings.Value;
    public IActionResult OnGet() => Redirect("/profile");

    public async Task<IActionResult> OnPostAsync([FromForm] string action)
    {
        var member = await users.GetUserAsync(User);
        if (member is null || member.Disabled) return Challenge();
        try
        {
            switch (action)
            {
                case "details":
                    var name = Field("name").Trim();
                    var phone = Field("phone").Trim();
                    if (name.Length is 0 or > 100) return Result("Enter your name (up to 100 characters).");
                    if (phone.Length > 30 || (phone.Length > 0 && !new PhoneAttribute().IsValid(phone)))
                        return Result("Enter a valid phone number.");
                    member.DisplayName = name;
                    if (phone != (member.PhoneNumber ?? ""))
                    {
                        member.PhoneNumber = phone.Length == 0 ? null : phone;
                        member.PhoneNumberConfirmed = false;
                    }
                    Check(await users.UpdateAsync(member));
                    return Result("Profile updated.",true);
                case "password":
                    var password = Field("password");
                    if (password.Length == 0 || password != Field("confirm"))
                        return Result("Enter matching new passwords.");
                    if (password == Field("current")) return Result("Choose a different password.");
                    member.ClearEmailChange();
                    Check(await users.ChangePasswordAsync(member,Field("current"),password));
                    await signIn.RefreshSignInAsync(member);
                    return Result("Password changed.",true);
                case "request":
                    return await SendCodes(member,Field("email").Trim());
                case "verify":
                    return await Verify(member);
                case "cancel":
                    member.ClearEmailChange();
                    Check(await users.UpdateAsync(member));
                    return Result("Email change cancelled.",true);
                default: return BadRequest();
            }
        }
        catch (ArgumentException ex) { return Result(ex.Message); }
        catch (DbUpdateException) { return Result("Profile changed or email unavailable. Refresh and try again."); }
    }

    private string Field(string name) => Request.Form[name].ToString();

    private IActionResult Result(string message, bool success = false)
    {
        TempData[success ? "ProfileSuccess" : "ProfileError"] = message;
        return Redirect("/profile");
    }

    private static string NewCode() => RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");

    private static string Proof(Member member, string current, string replacement) =>
        $"{member.Id}|{member.SecurityStamp}|{member.PendingEmail}|{current}|{replacement}";

    private async Task<IActionResult> SendCodes(Member member, string email)
    {
        if (email.Length is 0 or > 256 || !new EmailAddressAttribute().IsValid(email) ||
            !System.Net.Mail.MailAddress.TryCreate(email,out var address) || address.Address != email ||
            email.Any(c => !users.Options.User.AllowedUserNameCharacters.Contains(c)))
            return Result("Enter a valid email address.");
        if (users.NormalizeEmail(email) == member.NormalizedEmail)
            return Result("Enter a different email address.");
        if (member.EmailCodeSentAt?.AddSeconds(Policy.ResendSeconds) > DateTimeOffset.UtcNow)
            return Result($"Wait {Policy.ResendSeconds} seconds between code requests.");
        if (await users.FindByEmailAsync(email) != null || await users.FindByNameAsync(email) != null)
            return Result("This email address is unavailable.");

        var current = NewCode();
        var replacement = NewCode();
        while (replacement == current) replacement = NewCode();
        member.PendingEmail = email;
        member.EmailCodeFailures = 0;
        member.EmailCodeSentAt = DateTimeOffset.UtcNow;
        member.EmailChangeHash = users.PasswordHasher.HashPassword(member,Proof(member,current,replacement));
        Check(await users.UpdateAsync(member));
        try
        {
            await mail.SendAsync(member.Email!, AccountEmail.Verification(current, Policy.LifetimeMinutes, current: true));
            await mail.SendAsync(email, AccountEmail.Verification(replacement, Policy.LifetimeMinutes, current: false));
        }
        catch (Exception ex)
        {
            logger.LogError("Email verification delivery failed ({Type})", ex.GetType().Name);
            member.ClearEmailChange();
            Check(await users.UpdateAsync(member));
            return Result("Could not deliver both codes. Check the mail service and try again.");
        }
        return Result("Check both inboxes for your verification codes.",true);
    }

    private async Task<IActionResult> Verify(Member member)
    {
        var email = member.PendingEmail;
        if (email == null || member.EmailChangeHash == null || member.EmailCodeSentAt == null ||
            member.EmailCodeSentAt.Value.AddMinutes(Policy.LifetimeMinutes) <= DateTimeOffset.UtcNow)
            return Result("Request fresh codes. Your previous request is missing or expired.");

        var current = Field("oldCode").Trim();
        var replacement = Field("newCode").Trim();
        if (current.Length != 6 || replacement.Length != 6 ||
            users.PasswordHasher.VerifyHashedPassword(member,member.EmailChangeHash,
                Proof(member,current,replacement)) == PasswordVerificationResult.Failed)
        {
            var exhausted = ++member.EmailCodeFailures >= Policy.MaximumAttempts;
            if (exhausted) member.ClearEmailChange();
            Check(await users.UpdateAsync(member));
            return Result(exhausted ? "Too many attempts. Request fresh codes." : "Check both codes and try again.");
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        member.ClearEmailChange();
        var token = await users.GenerateChangeEmailTokenAsync(member,email);
        Check(await users.ChangeEmailAsync(member,email,token));
        Check(await users.SetUserNameAsync(member,email));
        await tx.CommitAsync();
        await signIn.RefreshSignInAsync(member);
        return Result("Email verified. Use the new address next time you sign in.",true);
    }
}

