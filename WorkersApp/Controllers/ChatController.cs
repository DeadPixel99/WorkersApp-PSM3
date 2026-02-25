using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using WorkersApp.Data;
using WorkersApp.Models.Chat;

namespace WorkersApp.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IHubContext<WorkersApp.Hubs.ChatHub> _hubContext;
        private readonly IWebHostEnvironment _environment;

        public ChatController(ApplicationDbContext context, UserManager<IdentityUser> userManager, IHubContext<WorkersApp.Hubs.ChatHub> hubContext, IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _hubContext = hubContext;
            _environment = environment;
        }

        public async Task<IActionResult> Index(int? chatId)
        {
            var userId = _userManager.GetUserId(User);
            var chats = await _context.Chats
                .Include(c => c.Members)
                .Where(c => c.Members.Any(m => m.UserId == userId))
                .ToListAsync();

            var notif = chats.FirstOrDefault(c => c.IsSystem);
            if (notif == null)
            {
                notif = new Chat { Name = "Notifications", CreatorId = userId!, IsSystem = true };
                notif.Members.Add(new ChatUser { UserId = userId! });
                _context.Chats.Add(notif);
                await _context.SaveChangesAsync();
                chats.Add(notif);
            }

            var displayNames = new Dictionary<int, string>();
            foreach (var chat in chats)
            {
                if (!chat.IsSystem && chat.Members.Count == 2)
                {
                    var otherId = chat.Members.First(m => m.UserId != userId).UserId;
                    var other = await _userManager.FindByIdAsync(otherId);
                    displayNames[chat.Id] = other?.Email ?? other?.UserName ?? chat.Name;
                }
                else
                {
                    displayNames[chat.Id] = chat.Name;
                }
            }

            // All registered users except current user
            var modifyUsers = await _userManager.Users
                .Where(u => u.Id != userId)
                .ToListAsync();

            // For the "start private chat" modal we filter out users that already
            // have a private chat with the current user
            var privateMembers = chats
                .Where(c => !c.IsSystem && c.Members.Count == 2)
                .SelectMany(c => c.Members)
                .Where(m => m.UserId != userId)
                .Select(m => m.UserId)
                .ToHashSet();

            var privateUsers = modifyUsers
                .Where(u => !privateMembers.Contains(u.Id))
                .ToList();

            ViewBag.Chats = chats;
            ViewBag.ChatDisplayNames = displayNames;
            // Users available for starting private chat
            ViewBag.AllUsers = privateUsers;
            // Users list for modifying group membership
            ViewBag.ModifyUsers = modifyUsers;
            ViewBag.CurrentChat = chatId;
            ViewBag.CurrentUserId = userId;
            return View();
        }

        public async Task<IActionResult> Edit(int id)
        {
            var chat = await _context.Chats.Include(c => c.Members).FirstOrDefaultAsync(c => c.Id == id);
            if (chat == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            if (chat.CreatorId != userId || (!chat.IsSystem && chat.Members.Count == 2)) return Forbid();
            var users = await _userManager.Users.ToListAsync();
            ViewBag.AllUsers = users;
            return View(chat);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, string name, List<string> users)
        {
            var chat = await _context.Chats.Include(c => c.Members).FirstOrDefaultAsync(c => c.Id == id);
            if (chat == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            if (chat.CreatorId != userId) return Forbid();
            chat.Name = name;
            var oldMembers = chat.Members.Select(m => m.UserId).ToList();
            chat.Members.Clear();

            // always keep creator in the chat
            var newMemberIds = users.Distinct().ToList();
            if (!newMemberIds.Contains(userId))
            {
                newMemberIds.Add(userId);
            }

            foreach (var u in newMemberIds)
            {
                chat.Members.Add(new ChatUser { UserId = u });
            }
            await _context.SaveChangesAsync();

            var added = chat.Members.Select(m => m.UserId).Except(oldMembers).ToList();
            var removed = oldMembers.Except(chat.Members.Select(m => m.UserId)).ToList();

            foreach (var uid in added)
            {
                string displayName;
                if (!chat.IsSystem && chat.Members.Count == 2)
                {
                    var otherId = chat.Members.First(m => m.UserId != uid).UserId;
                    var other = await _userManager.FindByIdAsync(otherId);
                    displayName = other?.Email ?? other?.UserName ?? chat.Name;
                }
                else
                {
                    displayName = chat.Name;
                }
                await _hubContext.Clients.User(uid).SendAsync("ChatAdded", new { chatId = id, displayName, creatorId = chat.CreatorId });
            }

            foreach (var uid in removed)
            {
                await _hubContext.Clients.User(uid).SendAsync("ChatRemoved", new { chatId = id });
            }

            var currentMembers = chat.Members.Select(m => m.UserId).ToList();
            foreach (var uid in currentMembers)
            {
                await _hubContext.Clients.User(uid).SendAsync("ChatUpdated", new { chatId = id, displayName = chat.Name });
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { chatId = id, displayName = chat.Name });
            return RedirectToAction("Index", new { chatId = id });
        }

        [HttpGet]
        public async Task<IActionResult> Messages(int chatId)
        {
            var userId = _userManager.GetUserId(User);
            var chat = await _context.Chats.FirstOrDefaultAsync(c => c.Id == chatId);
            if (chat == null) return NotFound();

            var isMember = await _context.ChatUsers.AnyAsync(cu => cu.ChatId == chatId && cu.UserId == userId);
            if (!isMember) return Forbid();

            var msgs = await _context.ChatMessages
                .Where(m => m.ChatId == chatId)
                .OrderBy(m => m.SentAt)
                .Join(_context.Users, m => m.SenderId, u => u.Id,
                    (m, u) => new
                    {
                        m.Id,
                        m.SenderId,
                        SenderEmail = u.Email ?? u.UserName ?? string.Empty,
                        m.Content,
                        SentAt = m.SentAt.ToString("s"),
                        Attachment = m.AttachmentPath,
                        AttachmentName = m.AttachmentName
                    })
                .ToListAsync();

            return Json(new { readOnly = chat.IsSystem, messages = msgs });
        }

        [HttpPost]
        public async Task<IActionResult> UploadAttachment(IFormFile file)
        {
            if (file == null || file.Length == 0) return BadRequest();

            var uploads = Path.Combine(_environment.WebRootPath, "uploads");
            Directory.CreateDirectory(uploads);
            var storedName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var path = Path.Combine(uploads, storedName);
            using (var stream = System.IO.File.Create(path))
            {
                await file.CopyToAsync(stream);
            }
            return Json(new { path = storedName, name = file.FileName });
        }

        public async Task<IActionResult> Download(string file, string name)
        {
            var message = await _context.ChatMessages
                .Include(m => m.Chat)
                .ThenInclude(c => c.Members)
                .FirstOrDefaultAsync(m => m.AttachmentPath == file);
            var userId = _userManager.GetUserId(User);
            if (message == null || !message.Chat.Members.Any(m => m.UserId == userId))
                return NotFound();

            var path = Path.Combine(_environment.WebRootPath, "uploads", file);
            if (!System.IO.File.Exists(path)) return NotFound();
            var bytes = await System.IO.File.ReadAllBytesAsync(path);
            return File(bytes, "application/octet-stream", name);
        }

        [HttpPost]
        public async Task<IActionResult> CreateGroup(string name)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(name)) return BadRequest();
            var chat = new Chat { Name = name, CreatorId = userId! };
            chat.Members.Add(new ChatUser { UserId = userId! });
            _context.Chats.Add(chat);
            await _context.SaveChangesAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { chatId = chat.Id, displayName = chat.Name });

            return RedirectToAction("Index", new { chatId = chat.Id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var chat = await _context.Chats.Include(c => c.Members).FirstOrDefaultAsync(c => c.Id == id);
            if (chat == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            if (chat.CreatorId != userId) return Forbid();
            var memberIds = chat.Members.Select(m => m.UserId).ToList();
            _context.Chats.Remove(chat);
            await _context.SaveChangesAsync();

            foreach (var uid in memberIds)
            {
                await _hubContext.Clients.User(uid).SendAsync("ChatRemoved", new { chatId = id });
            }

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Ok();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> StartPrivate(string userId)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (currentUserId == userId)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    return BadRequest();
                return RedirectToAction("Index");
            }

            var existing = await _context.Chats
                .Include(c => c.Members)
                .Where(c => !c.IsSystem && c.Members.Count == 2 &&
                       c.Members.Any(m => m.UserId == currentUserId) &&
                       c.Members.Any(m => m.UserId == userId))
                .FirstOrDefaultAsync();

            if (existing != null)
            {
                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    var other = await _userManager.FindByIdAsync(userId);
                    var name = other?.Email ?? other?.UserName ?? existing.Name;
                    return Json(new { chatId = existing.Id, displayName = name });
                }
                return RedirectToAction("Index", new { chatId = existing.Id });
            }

            var chat = new Chat { Name = "private", CreatorId = currentUserId! };
            chat.Members.Add(new ChatUser { UserId = currentUserId! });
            chat.Members.Add(new ChatUser { UserId = userId });
            _context.Chats.Add(chat);
            await _context.SaveChangesAsync();

            var from = await _userManager.FindByIdAsync(currentUserId!);
            var toUser = await _userManager.FindByIdAsync(userId);
            var msg = new ChatMessage
            {
                ChatId = chat.Id,
                SenderId = currentUserId!,
                Content = $"{from?.Email} started private chat with {toUser?.Email}",
                SentAt = DateTime.UtcNow
            };
            _context.ChatMessages.Add(msg);
            await _context.SaveChangesAsync();

            var displayForOther = from?.Email ?? from?.UserName ?? chat.Name;
            await _hubContext.Clients.User(userId).SendAsync("ChatAdded", new { chatId = chat.Id, displayName = displayForOther, creatorId = chat.CreatorId });

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var displayName = toUser?.Email ?? toUser?.UserName ?? chat.Name;
                return Json(new { chatId = chat.Id, displayName });
            }

            return RedirectToAction("Index", new { chatId = chat.Id });
        }
    }
}
