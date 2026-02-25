using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkersApp.Models
{
    public class TaskAttachment
    {
        public int Id { get; set; }

        [Required]
        public int TaskItemId { get; set; }

        [ForeignKey("TaskItemId")]
        public TaskItem TaskItem { get; set; } = null!;

        [Required]
        public int FileRecordId { get; set; }

        [ForeignKey("FileRecordId")]
        public FileRecord FileRecord { get; set; } = null!;
    }
}
