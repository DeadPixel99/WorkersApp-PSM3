using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WorkersApp.Models
{
    public class FileVersion
    {
        public int Id { get; set; }

        [Required]
        public int FileRecordId { get; set; }
        [ForeignKey("FileRecordId")]
        public FileRecord FileRecord { get; set; } = null!;

        [Required]
        [StringLength(260)]
        public string VersionName { get; set; } = string.Empty;

        [Required]
        [StringLength(260)]
        public string StoredFileName { get; set; } = string.Empty;

        [Required]
        [StringLength(260)]
        public string OriginalFileName { get; set; } = string.Empty;

        [Required]
        public string ContentType { get; set; } = string.Empty;

        public long Size { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }
}
