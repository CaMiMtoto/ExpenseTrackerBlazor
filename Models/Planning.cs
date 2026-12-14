using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTrackerServerApp.Models;

public enum TransactionKind { Expense, Income }

public class Receipt
{
    [Key, System.ComponentModel.DataAnnotations.Schema.DatabaseGenerated(System.ComponentModel.DataAnnotations.Schema.DatabaseGeneratedOption.None)]
    public int ExpenseItemId { get; set; }
    [MaxLength(200)] public string FileName { get; set; } = "";
    [MaxLength(32)] public string ContentType { get; set; } = "";
    public byte[] Content { get; set; } = [];
}

public class MonthlyBudget
{
    public int Id { get; set; }
    public DateOnly Month { get; set; }
    public int? CategoryId { get; set; }
    public ExpenseCategory? Category { get; set; }
    [Precision(18,2), Range(0.01, 1_000_000_000)]
    public decimal Limit { get; set; }
    [Range(1,100)] public int AlertPercent { get; set; } = 80;
}

public class SavingsGoal
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Precision(18,2), Range(0.01,1_000_000_000)] public decimal Target { get; set; }
    [Precision(18,2), Range(0,1_000_000_000)] public decimal Saved { get; set; }
    public DateOnly? TargetDate { get; set; }
    [Timestamp] public byte[] Version { get; set; } = [];
}

public class RecurringEntry
{
    public int Id { get; set; }
    [Required, StringLength(140)] public string Title { get; set; } = "";
    public TransactionKind Kind { get; set; }
    [Precision(18,2), Range(0.01,1_000_000_000)] public decimal Amount { get; set; }
    [Range(1,int.MaxValue,ErrorMessage="Select a category.")] public int CategoryId { get; set; }
    public ExpenseCategory? Category { get; set; }
    [StringLength(100)] public string? PaymentMethod { get; set; }
    public DateOnly NextDue { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    [Range(1,12)] public int IntervalMonths { get; set; } = 1;
    [Range(0,31)] public int ReminderDays { get; set; } = 3;
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public DateOnly? OriginalDue { get; set; }
    public int AnchorDay { get; set; }
    public bool Active { get; set; } = true;
    [MaxLength(450)] public string? NotifyUserId { get; set; }
    public DateOnly? NotifiedFor { get; set; }
    public bool NeedsAttention(DateOnly today) => Active && NextDue <= today.AddDays(ReminderDays);

    public void Advance()
    {
        var next = NextDue.AddMonths(IntervalMonths);
        NextDue = new DateOnly(next.Year,next.Month,Math.Min(AnchorDay,DateTime.DaysInMonth(next.Year,next.Month)));
    }
}

