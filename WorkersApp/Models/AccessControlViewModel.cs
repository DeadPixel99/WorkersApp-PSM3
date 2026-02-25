using System.Collections.Generic;

namespace WorkersApp.Models
{
    public class AccessControlUserEntry
    {
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public FileAccessLevel? AccessLevel { get; set; }
    }

    public class AccessControlViewModel
    {
        public int FileId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public List<AccessControlUserEntry> Users { get; set; } = new();
    }
}
