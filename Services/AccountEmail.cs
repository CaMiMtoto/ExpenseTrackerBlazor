using static System.Net.WebUtility;

namespace ExpenseTrackerServerApp.Services;

public sealed record AccountEmail(string Subject, string Text, string Html)
{
    public static AccountEmail Verification(string code, int minutes, bool current)
    {
        var title = current ? "Approve your email change" : "Verify your new email";
        var label = current ? "Current email code" : "New email code";
        var description = current
            ? "Enter this code in the Current field on your profile. We sent a separate code to your new address."
            : "Enter this code in the New field on your profile to confirm you own this address.";
        var panel = $"""
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#f2f1ee;border:1px solid #c8c7bf;">
              <tr><td align="center" style="padding:22px 4px">
                <div style="font-size:13px;line-height:20px;color:#1c1c1a;font-weight:bold">{label}</div>
                <div class="digits" style="font:bold 36px/50px 'Courier New',monospace;letter-spacing:6px;color:#1c1c1a;white-space:nowrap" dir="ltr">{HtmlEncode(code)}</div>
              </td></tr>
            </table>
            """;
        return Render(title, "Email verification", description, panel, $"{label}: {code}", minutes,
            "Never share these codes. If you didn’t request this change, ignore this email. Your address will stay the same.");
    }

    public static AccountEmail Password(string link, double minutes, bool invitation)
    {
        var title = invitation ? "Welcome to Expense Tracker" : "Reset your password";
        var description = invitation
            ? "Your administrator invited you to join the team. Choose a password to start tracking expenses."
            : "We received a request to reset your Expense Tracker password. Use the button below to choose a new one.";
        var button = invitation ? "Set my password" : "Reset my password";
        var url = HtmlEncode(link);
        var panel = $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0">
              <tr><td align="center" bgcolor="#aa3526" style="mso-padding-alt:16px">
                <a href="{url}" style="display:block;padding:16px 10px;color:#ffffff;text-decoration:none;font-weight:500;font-size:14px;line-height:22px">{button}</a>
              </td></tr>
            </table>
            <p style="margin:16px 0 0;font-size:13px;line-height:20px;color:#605e58">Button not working? Copy this link into your browser.</p>
            <div style="font-size:12px;line-height:18px;word-break:break-all;overflow-wrap:anywhere"><a href="{url}" style="color:#aa3526;word-break:break-all">{url}</a></div>
            """;
        return Render(title, invitation ? "Team invitation" : "Account recovery", description, panel,
            $"{button}: {link}", minutes, invitation ? "If you weren’t expecting this invitation, you can ignore this email."
                : "If you didn’t request this reset, ignore this email. Your password hasn’t changed.");
    }

    public static AccountEmail Reminder(string title, string amount, DateOnly due)
    {
        var text = $"{title} · {amount}";
        return Render("Recurring transaction reminder", "Schedule", "Open Recurring in Expense Tracker to record or skip this entry.",
            $"<p style=\"font-size:18px\">{HtmlEncode(text)}</p>", text, 0,
            "No money has moved automatically.", $"Due {due:yyyy-MM-dd}");
    }

    private static AccountEmail Render(string title, string category, string description, string panel,
        string plainAction, double minutes, string note, string? caption = null)
    {
        var expiration = caption ?? $"Valid for {minutes:g} {(minutes == 1 ? "minute" : "minutes")}";
        var plain = $"Expense Tracker\n\n{title}\n\n{description}\n\n{plainAction}\n\n{expiration}\n\n{note}";
        var html = $$"""
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
              <meta name="x-apple-disable-message-reformatting">
              <title>{{title}}</title>
              <style>
                @media screen and (max-width:480px) {
                  .outer { padding:12px 6px !important; }
                  .inset { padding:24px 18px !important; }
                  .heading { font-size:24px !important;line-height:30px !important; }
                  .digits { font-size:28px !important;letter-spacing:3px !important; }
                  .brand { font-size:17px !important; }
                }
              </style>
            </head>
            <body style="margin:0;padding:0;background:#f2f1ee;font-family:'Geist Mono','Courier New',monospace;color:#1c1c1a">
              <div style="display:none;max-height:0;overflow:hidden;mso-hide:all">{{category}} · {{expiration}}. {{description}}</div>
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" bgcolor="#f2f1ee">
                <tr><td class="outer" align="center" style="padding:40px 14px">
                <!--[if mso]><table role="presentation" width="560" cellpadding="0" cellspacing="0"><tr><td><![endif]-->
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" bgcolor="#faf9f6" style="table-layout:fixed;max-width:560px;border:1px solid #c8c7bf;text-align:left">
                  <tr><td class="inset" bgcolor="#e8e6e1" style="padding:24px 32px;border-bottom:1px solid #1c1c1a">
                    <table role="presentation" cellpadding="0" cellspacing="0"><tr>
                      <td width="56"><img src="cid:wallet@expense-tracker" width="44" height="44" alt="" style="display:block;border:0"></td>
                      <td class="brand" style="font:400 22px/28px 'Archivo',Arial,sans-serif;color:#1c1c1a">Expense Tracker</td>
                    </tr></table>
                  </td></tr>
                  <tr><td class="inset" style="padding:32px;font-family:'Geist Mono','Courier New',monospace">
                    <div style="font-size:11px;line-height:18px;letter-spacing:.8px;font-weight:500;color:#1c1c1a;text-transform:uppercase">{{category}}</div>
                    <h1 class="heading" style="margin:8px 0 14px;font:400 32px/36px 'Archivo',Arial,sans-serif;letter-spacing:-0.6px;color:#1c1c1a">{{title}}</h1>
                    <p style="margin:0 0 24px;color:#605e58;font-size:14px;line-height:22px">{{description}}</p>
                    {{panel}}
                    <p style="margin:16px 0 24px;color:#1c1c1a;text-align:center;font-size:14px;line-height:20px;font-weight:bold">{{expiration}}</p>
                    <div style="border-top:1px solid #c8c7bf;padding-top:20px;color:#605e58;font-size:14px;line-height:22px">{{note}}</div>
                  </td></tr>
                </table>
                <!--[if mso]></td></tr></table><![endif]-->
                <p style="margin:20px 0 0;color:#605e58;font-size:12px;line-height:18px">Expense Tracker · Automated account email</p>
                </td></tr>
              </table>
            </body></html>
            """;
        return new(title,plain,html);
    }
}


