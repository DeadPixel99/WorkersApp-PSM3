using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkersApp.Models
{
    public enum FileAccessLevel
    {
        Read = 0,
        Update = 1,
        Delete = 2
    }

    public class FileAccess
    {
        public int Id { get; set; }

        [Required]
        public int FileRecordId { get; set; }

        [ForeignKey("FileRecordId")]
        public FileRecord FileRecord { get; set; } = null!;

        [Required]
        public string TargetUserId { get; set; } = string.Empty;

        [Required]
        public FileAccessLevel AccessLevel { get; set; }
    }
}
