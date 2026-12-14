using ExpenseTrackerServerApp.Data;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTrackerServerApp.Services;

public sealed class ReminderWorker(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<ReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = Math.Clamp(config.GetValue("Reminders:PollSeconds",300), 10, 86400);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(interval));
        do
        {
            try { await Notify(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogError(ex,"Unable to check recurring reminders."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task Notify(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mail = scope.ServiceProvider.GetRequiredService<AccountMail>();
        var money = scope.ServiceProvider.GetRequiredService<LedgerFormat>();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var due = await (from r in db.RecurringEntries.AsNoTracking()
                         join u in db.Users on r.NotifyUserId equals u.Id
                         where !u.Disabled && u.Email != null && r.Active && r.NotifiedFor != r.NextDue
                             && r.NextDue <= today.AddDays(r.ReminderDays)
                         select new { Entry = r, u.Email }).ToListAsync(token);
        foreach (var reminder in due)
        {
            var r = reminder.Entry;
            var occurrence = db.RecurringEntries.Where(x => x.Id == r.Id && x.NextDue == r.NextDue &&
                x.NotifyUserId == r.NotifyUserId);
            // Claim one occurrence even when multiple instances poll together.
            var claimed = await occurrence.Where(x => x.Active && x.NotifiedFor != x.NextDue)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.NotifiedFor, r.NextDue),token);
            if (claimed == 0) continue;
            try
            {
                await mail.SendAsync(reminder.Email!, AccountEmail.Reminder(r.Title,money.Amount(r.Amount),r.NextDue));
            }
            catch (Exception ex)
            {
                await occurrence.ExecuteUpdateAsync(s => s.SetProperty(x => x.NotifiedFor,(DateOnly?)null),token);
                logger.LogWarning("Reminder {Id} delivery failed ({Type}).",r.Id,ex.GetType().Name);
            }
        }
    }
}
