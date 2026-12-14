using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpenseTrackerServerApp.Models
{
    public class Transaction
    {
        public int Id { get; set; }
        public TransactionKind Kind { get; set; }
        public Receipt? Attachment { get; set; }

        [Required, StringLength(140)] public string Title { get; set; } = string.Empty;

        [Range(0.01, 1_000_000_000, ErrorMessage = "Amount must be greater than zero.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required] public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Select a category.")]
        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        [StringLength(100)] public string? PaymentMethod { get; set; } // e.g., Cash, Mobile Money, Card, Bank Transfer

        [StringLength(500)] public string? Notes { get; set; }

        public TransactionStatus Status { get; set; } = TransactionStatus.Draft;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }


        [StringLength(2000)]
        [DataType(DataType.MultilineText)]
        [Column(TypeName = "nvarchar(2000)")]
        [DisplayName("Review Note")]
        public string? ReviewNote { get; set; }
    }
}