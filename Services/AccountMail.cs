using System.Net;
using System.Net.Mail;
using System.Text;

namespace ExpenseTrackerServerApp.Services;

public sealed class EmailChangeOptions
{
    public int LifetimeMinutes { get; set; }
    public int ResendSeconds { get; set; }
    public int MaximumAttempts { get; set; }
}

public sealed class AccountMail(IConfiguration config, IWebHostEnvironment environment)
{
    public async Task SendAsync(string destination, AccountEmail email)
    {
        var host = config["Mail:Host"] ?? throw new InvalidOperationException("Configure Mail:Host.");
        var local = environment.IsDevelopment() && (host is "localhost" or "127.0.0.1" or "::1");
        using var smtp = new SmtpClient(host, config.GetValue("Mail:Port",587))
        {
            EnableSsl = !local || config.GetValue("Mail:EnableSsl",true)
        };
        if ((!local || config.GetValue("Mail:Authenticate",true)) &&
            !string.IsNullOrWhiteSpace(config["Mail:Username"]))
            smtp.Credentials = new NetworkCredential(config["Mail:Username"],config["Mail:Password"]);
        using var message = new MailMessage(config["Mail:From"]!, destination)
        {
            Subject = email.Subject,
            SubjectEncoding = Encoding.UTF8
        };
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(email.Text, Encoding.UTF8, "text/plain"));
        var html = AlternateView.CreateAlternateViewFromString(email.Html, Encoding.UTF8, "text/html");
        message.AlternateViews.Add(html);
        var logo = typeof(AccountMail).Assembly.GetManifestResourceStream("ExpenseTracker.Wallet.png")
            ?? throw new InvalidOperationException("Missing email logo.");
        html.LinkedResources.Add(new LinkedResource(logo, "image/png")
        {
            ContentId = "wallet@expense-tracker",
            TransferEncoding = System.Net.Mime.TransferEncoding.Base64
        });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await smtp.SendMailAsync(message,timeout.Token);
    }
}

