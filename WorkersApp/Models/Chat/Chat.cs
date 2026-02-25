using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace WorkersApp.Models.Chat
{
    public class Chat
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string CreatorId { get; set; } = string.Empty;

        public bool IsSystem { get; set; }

        public virtual ICollection<ChatUser> Members { get; set; } = new List<ChatUser>();
        public virtual ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    }
}
