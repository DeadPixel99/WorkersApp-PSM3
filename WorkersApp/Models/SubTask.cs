using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkersApp.Models
{
    public class SubTask
    {
        public int Id { get; set; }

        [Required]
        public int TaskItemId { get; set; }

        [ForeignKey("TaskItemId")]
        public TaskItem TaskItem { get; set; } = null!;

        [Required]
        [StringLength(200)]
        public string Description { get; set; } = string.Empty;

        public bool IsDone { get; set; }

        public int Order { get; set; }
    }
}
