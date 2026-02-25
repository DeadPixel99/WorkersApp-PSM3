using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using WorkersApp.Data;
using WorkersApp.Models;
using WorkersApp.Services;

namespace WorkersApp.Controllers
{
    [Authorize]
    public class TasksController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly NotificationService _notifications;

        public TasksController(ApplicationDbContext context, UserManager<IdentityUser> userManager, IWebHostEnvironment environment, NotificationService notifications)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
            _notifications = notifications;
        }

        public async Task<IActionResult> Index(string? filter)
        {
            var userId = _userManager.GetUserId(User);

            var baseQuery = _context.TaskItems
                .Include(t => t.Creator)
                .Include(t => t.SubTasks)
                .Include(t => t.Assignee)
                .Include(t => t.Reviewer)
                .AsQueryable();

            var listQuery = baseQuery.Where(t =>
                t.Creator.Id == userId || t.AssigneeId == userId || t.ReviewerId == userId);

            switch (filter)
            {
                case "assigned-open":
                    listQuery = listQuery.Where(t => t.AssigneeId == userId && t.Status != Models.TaskStatus.Closed);
                    break;
                case "review-open":
                    listQuery = listQuery.Where(t => t.ReviewerId == userId && t.Status != Models.TaskStatus.Closed);
                    break;
                case "assigned":
                    listQuery = listQuery.Where(t => t.AssigneeId == userId);
                    break;
                case "review":
                    listQuery = listQuery.Where(t => t.ReviewerId == userId);
                    break;
            }

            var tasks = await listQuery.ToListAsync();

            var unclosedAssignedCount = await _context.TaskItems
                .CountAsync(t => t.AssigneeId == userId && t.Status != Models.TaskStatus.Closed);
            var unclosedReviewCount = await _context.TaskItems
                .CountAsync(t => t.ReviewerId == userId && t.Status != Models.TaskStatus.Closed);
            var totalAssignedCount = await _context.TaskItems
                .CountAsync(t => t.AssigneeId == userId);

            var reviewTasks = await _context.TaskItems
                .Include(t => t.Assignee)
                .Where(t => t.ReviewerId == userId && t.Status == Models.TaskStatus.Completed)
                .ToListAsync();

            var model = new TaskIndexViewModel
            {
                Tasks = tasks,
                ReviewTasks = reviewTasks,
                UnclosedAssignedCount = unclosedAssignedCount,
                UnclosedReviewCount = unclosedReviewCount,
                TotalAssignedCount = totalAssignedCount,
                Filter = filter ?? string.Empty
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["UserList"] = new SelectList(_userManager.Users, "Id", "UserName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaskItem model)
        {
            model.Creator = await _userManager.GetUserAsync(User);
            ModelState.Remove(nameof(TaskItem.Creator));

            if (ModelState.IsValid)
            {
                model.CreatedAt = DateTime.UtcNow;
                model.UpdatedAt = DateTime.UtcNow;
                _context.TaskItems.Add(model);
                await _context.SaveChangesAsync();

                if (!string.IsNullOrEmpty(model.AssigneeId) && model.AssigneeId != _userManager.GetUserId(User))
                {
                    var url = Url.Action("Details", "Tasks", new { id = model.Id }, Request.Scheme);
                    await _notifications.SendNotificationAsync(_userManager.GetUserId(User)!, model.AssigneeId!, $"You're assigned to \"{model.Title}\" ({url})");
                }

                return RedirectToAction(nameof(Index));
            }
            ViewData["UserList"] = new SelectList(_userManager.Users, "Id", "UserName", model.AssigneeId);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var task = await _context.TaskItems
                .Include(t => t.Creator)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
            {
                return NotFound();
            }
            if (task.Creator.Id != _userManager.GetUserId(User))
            {
                return Forbid();
            }
            ViewData["UserList"] = new SelectList(_userManager.Users, "Id", "UserName", task.AssigneeId);
            return View(task);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, TaskItem model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            var task = await _context.TaskItems
                .Include(t => t.Creator)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
            {
                return NotFound();
            }
            if (task.Creator.Id != _userManager.GetUserId(User))
            {
                return Forbid();
            }

            ModelState.Remove(nameof(TaskItem.Creator));

            if (ModelState.IsValid)
            {
                task.Title = model.Title;
                task.Description = model.Description;
                task.DueDate = model.DueDate;
                task.AssigneeId = model.AssigneeId;
                task.ReviewerId = model.ReviewerId;
                task.Status = model.Status;
                task.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["UserList"] = new SelectList(_userManager.Users, "Id", "UserName", model.AssigneeId);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var task = await _context.TaskItems
                .Include(t => t.Creator)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
            {
                return NotFound();
            }
            if (task.Creator.Id != _userManager.GetUserId(User))
            {
                return Forbid();
            }
            return View(task);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var task = await _context.TaskItems
                .Include(t => t.Creator)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
            {
                return NotFound();
            }
            if (task.Creator.Id != _userManager.GetUserId(User))
            {
                return Forbid();
            }
            _context.TaskItems.Remove(task);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Details(int id)
        {
            var task = await _context.TaskItems
                .Include(t => t.SubTasks)
                .Include(t => t.Comments).ThenInclude(c => c.Author)
                .Include(t => t.Attachments).ThenInclude(a => a.FileRecord)
                .Include(t => t.Assignee)
                .Include(t => t.Reviewer)
                .Include(t => t.Creator)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
            {
                return NotFound();
            }
            return View(task);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSubTask(int id, string description)
        {
            var task = await _context.TaskItems
                .Include(t => t.Creator)
                .Include(t => t.Reviewer)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            if (task.Creator.Id != userId && task.ReviewerId != userId)
                return Forbid();

            if (string.IsNullOrWhiteSpace(description))
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            var order = await _context.SubTasks.Where(s => s.TaskItemId == id).CountAsync();
            var st = new SubTask
            {
                TaskItemId = id,
                Description = description,
                Order = order
            };
            _context.SubTasks.Add(st);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int id, string text)
        {
            var task = await _context.TaskItems
                .Include(t => t.Creator)
                .Include(t => t.Assignee)
                .Include(t => t.Reviewer)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            if (task.Creator.Id != userId && task.AssigneeId != userId && task.ReviewerId != userId)
                return Forbid();

            if (string.IsNullOrWhiteSpace(text))
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            var comment = new TaskComment
            {
                TaskItemId = id,
                AuthorId = userId!,
                Text = text,
                CreatedAt = DateTime.UtcNow
            };
            _context.TaskComments.Add(comment);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAttachment(int id, IFormFile file)
        {
            var task = await _context.TaskItems
                .Include(t => t.Creator)
                .Include(t => t.Assignee)
                .Include(t => t.Reviewer)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (task == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            if (task.Creator.Id != userId && task.AssigneeId != userId && task.ReviewerId != userId)
                return Forbid();

            if (file == null || file.Length == 0)
                return RedirectToAction(nameof(Details), new { id });

            var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsPath);
            var storedName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsPath, storedName);
            using (var stream = System.IO.File.Create(filePath))
            {
                await file.CopyToAsync(stream);
            }

            var record = new FileRecord
            {
                UserId = userId!,
                OriginalFileName = file.FileName,
                StoredFileName = storedName,
                ContentType = file.ContentType,
                Size = file.Length,
                UploadedAt = DateTime.UtcNow
            };

            _context.FileRecords.Add(record);
            await _context.SaveChangesAsync();

            _context.TaskAttachments.Add(new TaskAttachment
            {
                TaskItemId = id,
                FileRecordId = record.Id
            });
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttachment(int id)
        {
            var attachment = await _context.TaskAttachments
                .Include(a => a.FileRecord)
                .Include(a => a.TaskItem).ThenInclude(t => t.Creator)
                .Include(a => a.TaskItem).ThenInclude(t => t.Assignee)
                .Include(a => a.TaskItem).ThenInclude(t => t.Reviewer)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (attachment == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var task = attachment.TaskItem;
            if (task.Creator.Id != userId && task.AssigneeId != userId && task.ReviewerId != userId)
                return Forbid();

            var path = Path.Combine(_environment.WebRootPath, "uploads", attachment.FileRecord.StoredFileName);
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }

            _context.FileRecords.Remove(attachment.FileRecord);
            _context.TaskAttachments.Remove(attachment);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = task.Id });
        }

        public async Task<IActionResult> DownloadAttachment(int id)
        {
            var attachment = await _context.TaskAttachments
                .Include(a => a.FileRecord)
                .Include(a => a.TaskItem).ThenInclude(t => t.Creator)
                .Include(a => a.TaskItem).ThenInclude(t => t.Assignee)
                .Include(a => a.TaskItem).ThenInclude(t => t.Reviewer)
                .FirstOrDefaultAsync(a => a.Id == id);
            if (attachment == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var task = attachment.TaskItem;
            if (task.Creator.Id != userId && task.AssigneeId != userId && task.ReviewerId != userId)
                return Forbid();

            var path = Path.Combine(_environment.WebRootPath, "uploads", attachment.FileRecord.StoredFileName);
            if (!System.IO.File.Exists(path))
                return NotFound();

            var bytes = await System.IO.File.ReadAllBytesAsync(path);
            return File(bytes, attachment.FileRecord.ContentType, attachment.FileRecord.OriginalFileName);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteSubTask(int id)
        {
            var subTask = await _context.SubTasks
                .Include(st => st.TaskItem).ThenInclude(t => t.Creator)
                .Include(st => st.TaskItem).ThenInclude(t => t.Reviewer)
                .FirstOrDefaultAsync(st => st.Id == id);
            if (subTask == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var task = subTask.TaskItem;
            if (task.Creator.Id != userId && task.ReviewerId != userId)
                return Forbid();

            subTask.IsDone = true;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = task.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSubTask(int id)
        {
            var subTask = await _context.SubTasks
                .Include(st => st.TaskItem).ThenInclude(t => t.Creator)
                .Include(st => st.TaskItem).ThenInclude(t => t.Reviewer)
                .FirstOrDefaultAsync(st => st.Id == id);
            if (subTask == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var task = subTask.TaskItem;
            if (task.Creator.Id != userId && task.ReviewerId != userId)
                return Forbid();

            _context.SubTasks.Remove(subTask);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = task.Id });
        }
    }
}
