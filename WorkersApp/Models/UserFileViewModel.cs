namespace WorkersApp.Models
{
    public class UserFileViewModel
    {
        public FileRecord Record { get; set; } = null!;
        public bool IsShared { get; set; }
        public string SharedByEmail { get; set; } = string.Empty;
        public FileAccessLevel? AccessLevel { get; set; }
    }
}
