using ExpenseTrackerServerApp.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;



namespace ExpenseTrackerServerApp.Services;

public class Recovery(AccountMail mail, Microsoft.Extensions.Options.IOptions<DataProtectionTokenProviderOptions> tokens, IConfiguration config, UserManager<Member> users)
{
    public async Task SendAsync(Member member, bool invitation = false)
    {
        var origin = new Uri(config["Mail:BaseUrl"] ?? throw new InvalidOperationException("Missing Mail:BaseUrl"));
        if (origin.Scheme != "https" && !origin.IsLoopback) throw new InvalidOperationException("HTTPS required");
        var token = await users.GeneratePasswordResetTokenAsync(member);
        var link = QueryHelpers.AddQueryString(new Uri(origin,"/reset").AbsoluteUri,
            new Dictionary<string,string?> { ["id"] = member.Id, ["code"] = token });
        await mail.SendAsync(member.Email!, AccountEmail.Password(link, tokens.Value.TokenLifespan.TotalMinutes, invitation));
    }
}
