using System;

namespace WorkersApp.Models.Chat
{
    public class ChatMessage
    {
        public int Id { get; set; }

        public int ChatId { get; set; }
        public Chat Chat { get; set; } = null!;

        public string SenderId { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public DateTime SentAt { get; set; }

        public string? AttachmentPath { get; set; }

        public string? AttachmentName { get; set; }
    }
}
