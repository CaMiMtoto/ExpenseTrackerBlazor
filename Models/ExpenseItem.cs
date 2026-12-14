using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpenseTrackerServerApp.Models
{
    public class ExpenseItem
    {
        public int Id { get; set; }
        public TransactionKind Kind { get; set; }
        public Receipt? Attachment { get; set; }

        [Required, StringLength(140)]
        public string Title { get; set; } = string.Empty;

        [Range(0.01, 1_000_000_000, ErrorMessage = "Amount must be greater than zero.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        public DateOnly ExpenseDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Select a category.")]
        public int ExpenseCategoryId { get; set; }
        public ExpenseCategory? Category { get; set; }

        [StringLength(100)]
        public string? PaymentMethod { get; set; } // e.g., Cash, Mobile Money, Card, Bank Transfer

        [StringLength(500)]
        public string? Notes { get; set; }

        public ExpenseStatus Status { get; set; } = ExpenseStatus.Draft;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewNote { get; set; }
    }
}


