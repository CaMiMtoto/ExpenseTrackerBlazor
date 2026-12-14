using System.ComponentModel.DataAnnotations;

namespace ExpenseTrackerServerApp.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required, StringLength(80)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
}
