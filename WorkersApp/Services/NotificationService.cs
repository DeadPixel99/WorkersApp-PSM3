using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WorkersApp.Data;
using WorkersApp.Hubs;
using WorkersApp.Models.Chat;

namespace WorkersApp.Services
{
    public class NotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IHubContext<ChatHub> _hubContext;

        public NotificationService(ApplicationDbContext context, UserManager<IdentityUser> userManager, IHubContext<ChatHub> hubContext)
        {
            _context = context;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        public async Task SendNotificationAsync(string senderId, string recipientId, string message)
        {
            // Ensure recipient has notifications chat
            var chat = await _context.Chats
                .Include(c => c.Members)
                .FirstOrDefaultAsync(c => c.IsSystem && c.Members.Any(m => m.UserId == recipientId));
            if (chat == null)
            {
                chat = new Chat { Name = "Notifications", CreatorId = recipientId, IsSystem = true };
                chat.Members.Add(new ChatUser { UserId = recipientId });
                _context.Chats.Add(chat);
                await _context.SaveChangesAsync();
            }

            var chatMessage = new ChatMessage
            {
                ChatId = chat.Id,
                SenderId = senderId,
                Content = message,
                SentAt = DateTime.UtcNow
            };
            _context.ChatMessages.Add(chatMessage);
            await _context.SaveChangesAsync();

            var sender = await _userManager.FindByIdAsync(senderId);
            var email = sender?.Email ?? sender?.UserName ?? string.Empty;

            await _hubContext.Clients.User(recipientId).SendAsync("ReceiveMessage", new
            {
                chatId = chat.Id,
                senderId,
                senderEmail = email,
                content = message,
                sentAt = chatMessage.SentAt.ToString("s"),
                attachment = (string?)null,
                attachmentName = (string?)null
            });
        }
    }
}
