using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WorkersApp.Data;
using WorkersApp.Models.Chat;

namespace WorkersApp.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ChatHub(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            if (userId != null)
            {
                var chatIds = await _context.ChatUsers.Where(cu => cu.UserId == userId).Select(cu => cu.ChatId).ToListAsync();
                foreach (var id in chatIds)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"chat-{id}");
                }
            }
            await base.OnConnectedAsync();
        }

        public async Task SendMessage(int chatId, string message, string? attachmentPath, string? attachmentName)
        {
            var userId = Context.UserIdentifier;
            if (userId == null) return;
            var chat = await _context.Chats.FirstOrDefaultAsync(c => c.Id == chatId);
            if (chat == null || chat.IsSystem) return;
            var isMember = await _context.ChatUsers.AnyAsync(cu => cu.ChatId == chatId && cu.UserId == userId);
            if (!isMember) return;
            var msg = new ChatMessage { ChatId = chatId, SenderId = userId, Content = message, SentAt = DateTime.UtcNow, AttachmentPath = attachmentPath, AttachmentName = attachmentName };
            _context.ChatMessages.Add(msg);
            await _context.SaveChangesAsync();

            var user = await _userManager.FindByIdAsync(userId);
            var email = user?.Email ?? user?.UserName ?? string.Empty;

            await Clients.Group($"chat-{chatId}").SendAsync("ReceiveMessage", new
            {
                chatId,
                senderId = userId,
                senderEmail = email,
                content = message,
                sentAt = msg.SentAt.ToString("s"),
                attachment = attachmentPath,
                attachmentName = attachmentName
            });
        }

        public async Task JoinChat(int chatId)
        {
            var userId = Context.UserIdentifier;
            if (userId == null) return;
            var isMember = await _context.ChatUsers.AnyAsync(cu => cu.ChatId == chatId && cu.UserId == userId);
            if (!isMember) return;
            await Groups.AddToGroupAsync(Context.ConnectionId, $"chat-{chatId}");
        }

        public async Task LeaveChat(int chatId)
        {
            var userId = Context.UserIdentifier;
            if (userId == null) return;
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"chat-{chatId}");
        }
    }
}
