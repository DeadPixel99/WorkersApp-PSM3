using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkersApp.Models
{
    public class SubGoal
    {
        public int Id { get; set; }

        [Required]
        public int GoalId { get; set; }

        [ForeignKey(nameof(GoalId))]
        public Goal Goal { get; set; } = null!;

        [Required]
        [StringLength(200)]
        public string Description { get; set; } = string.Empty;

        public bool IsDone { get; set; }

        public int Order { get; set; }

        [Range(1,5)]
        public int? Rating { get; set; }

        public string? Feedback { get; set; }
    }
}
