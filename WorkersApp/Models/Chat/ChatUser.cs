namespace WorkersApp.Models.Chat
{
    public class ChatUser
    {
        public int Id { get; set; }

        public int ChatId { get; set; }
        public Chat Chat { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;
    }
}
