using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorkersApp.Data;
using WorkersApp.Models;
using WorkersApp.Services;

namespace WorkersApp.Controllers
{
    [Authorize]
    public class FileExchangeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly NotificationService _notifications;

        public FileExchangeController(ApplicationDbContext context, UserManager<IdentityUser> userManager, IWebHostEnvironment environment, NotificationService notifications)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
            _notifications = notifications;
        }

        private async Task<FileAccessLevel?> GetAccessLevel(int fileId, string userId)
        {
            var access = await _context.FileAccesses
                .FirstOrDefaultAsync(a => a.FileRecordId == fileId && a.TargetUserId == userId);
            return access?.AccessLevel;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var ownFiles = await _context.FileRecords
                .Where(f => f.UserId == userId)
                .ToListAsync();

            var shared = await _context.FileAccesses
                .Include(fa => fa.FileRecord)
                .Where(fa => fa.TargetUserId == userId)
                .ToListAsync();

            var result = new List<UserFileViewModel>();

            foreach (var f in ownFiles)
            {
                result.Add(new UserFileViewModel
                {
                    Record = f,
                    IsShared = false
                });
            }

            foreach (var s in shared)
            {
                var owner = await _userManager.FindByIdAsync(s.FileRecord.UserId);
                result.Add(new UserFileViewModel
                {
                    Record = s.FileRecord,
                    IsShared = true,
                    SharedByEmail = owner?.Email ?? string.Empty,
                    AccessLevel = s.AccessLevel
                });
            }

            return View(result);
        }

        [HttpGet]
        public IActionResult Upload()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError(string.Empty, "Please select a file.");
                return View();
            }
            if (file.Length > 100 * 1024 * 1024)
            {
                ModelState.AddModelError(string.Empty, "File exceeds 100 MB limit.");
                return View();
            }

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
                UserId = _userManager.GetUserId(User)!,
                OriginalFileName = file.FileName,
                StoredFileName = storedName,
                ContentType = file.ContentType,
                Size = file.Length,
                UploadedAt = DateTime.UtcNow
            };

            _context.FileRecords.Add(record);
            await _context.SaveChangesAsync();

            var version = new FileVersion
            {
                FileRecordId = record.Id,
                VersionName = "initial",
                StoredFileName = storedName,
                OriginalFileName = file.FileName,
                ContentType = file.ContentType,
                Size = file.Length,
                UploadedAt = DateTime.UtcNow
            };

            _context.FileVersions.Add(version);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Download(int id)
        {
            var record = await _context.FileRecords.FindAsync(id);
            var userId = _userManager.GetUserId(User);
            if (record == null)
            {
                return NotFound();
            }
            if (record.UserId != userId)
            {
                var level = await GetAccessLevel(id, userId);
                if (level == null)
                {
                    return NotFound();
                }
            }
            var path = Path.Combine(_environment.WebRootPath, "uploads", record.StoredFileName);
            if (!System.IO.File.Exists(path))
            {
                return NotFound();
            }
            var bytes = await System.IO.File.ReadAllBytesAsync(path);
            return File(bytes, record.ContentType, record.OriginalFileName);
        }

        public async Task<IActionResult> Versions(int id)
        {
            var record = await _context.FileRecords.FindAsync(id);
            var userId = _userManager.GetUserId(User);
            if (record == null)
            {
                return NotFound();
            }
            if (record.UserId != userId)
            {
                var level = await GetAccessLevel(id, userId);
                if (level == null || level < FileAccessLevel.Update)
                {
                    return NotFound();
                }
            }
            var versions = await _context.FileVersions.Where(v => v.FileRecordId == id)
                .OrderByDescending(v => v.UploadedAt).ToListAsync();
            ViewBag.FileId = id;
            ViewBag.FileName = record.OriginalFileName;
            return View(versions);
        }

        [HttpGet]
        public async Task<IActionResult> UploadVersion(int id)
        {
            var record = await _context.FileRecords.FindAsync(id);
            var userId = _userManager.GetUserId(User);
            if (record == null)
            {
                return NotFound();
            }
            if (record.UserId != userId)
            {
                var level = await GetAccessLevel(id, userId);
                if (level == null || level < FileAccessLevel.Update)
                {
                    return NotFound();
                }
            }
            ViewBag.FileId = id;
            ViewBag.FileName = record.OriginalFileName;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadVersion(int id, string versionName, IFormFile file)
        {
            var record = await _context.FileRecords.FindAsync(id);
            var userId = _userManager.GetUserId(User);
            if (record == null)
            {
                return NotFound();
            }
            if (record.UserId != userId)
            {
                var level = await GetAccessLevel(id, userId);
                if (level == null || level < FileAccessLevel.Update)
                {
                    return NotFound();
                }
            }

            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError(string.Empty, "Please select a file.");
            }
            if (string.IsNullOrWhiteSpace(versionName))
            {
                ModelState.AddModelError(string.Empty, "Version name required.");
            }
            if (!ModelState.IsValid)
            {
                ViewBag.FileId = id;
                ViewBag.FileName = record.OriginalFileName;
                return View();
            }
            if (file.Length > 100 * 1024 * 1024)
            {
                ModelState.AddModelError(string.Empty, "File exceeds 100 MB limit.");
                ViewBag.FileId = id;
                ViewBag.FileName = record.OriginalFileName;
                return View();
            }

            var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsPath);
            var storedName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
            var filePath = Path.Combine(uploadsPath, storedName);
            using (var stream = System.IO.File.Create(filePath))
            {
                await file.CopyToAsync(stream);
            }

            var version = new FileVersion
            {
                FileRecordId = id,
                VersionName = versionName,
                StoredFileName = storedName,
                OriginalFileName = file.FileName,
                ContentType = file.ContentType,
                Size = file.Length,
                UploadedAt = DateTime.UtcNow
            };

            record.StoredFileName = storedName;
            record.OriginalFileName = file.FileName;
            record.ContentType = file.ContentType;
            record.Size = file.Length;
            record.UploadedAt = DateTime.UtcNow;

            _context.FileVersions.Add(version);
            _context.FileRecords.Update(record);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Versions), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreVersion(int id)
        {
            var version = await _context.FileVersions.Include(v => v.FileRecord)
                .FirstOrDefaultAsync(v => v.Id == id);
            var userId = _userManager.GetUserId(User);
            if (version == null)
            {
                return NotFound();
            }
            if (version.FileRecord.UserId != userId)
            {
                var level = await GetAccessLevel(version.FileRecordId, userId);
                if (level == null || level < FileAccessLevel.Delete)
                {
                    return NotFound();
                }
            }

            var uploadsPath = Path.Combine(_environment.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsPath);

            var newStoredName = Guid.NewGuid().ToString() + Path.GetExtension(version.OriginalFileName);
            var sourcePath = Path.Combine(uploadsPath, version.StoredFileName);
            var newFilePath = Path.Combine(uploadsPath, newStoredName);
            System.IO.File.Copy(sourcePath, newFilePath, true);

            var restoredName = $"{version.VersionName}_restored_{DateTime.UtcNow:yyyyMMddHHmmss}";

            var newVersion = new FileVersion
            {
                FileRecordId = version.FileRecordId,
                VersionName = restoredName,
                StoredFileName = newStoredName,
                OriginalFileName = version.OriginalFileName,
                ContentType = version.ContentType,
                Size = version.Size,
                UploadedAt = DateTime.UtcNow
            };

            var record = version.FileRecord;
            record.StoredFileName = newStoredName;
            record.OriginalFileName = version.OriginalFileName;
            record.ContentType = version.ContentType;
            record.Size = version.Size;
            record.UploadedAt = DateTime.UtcNow;

            _context.FileVersions.Add(newVersion);
            _context.FileRecords.Update(record);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Versions), new { id = record.Id });
        }

        [HttpGet]
        public async Task<IActionResult> AccessControl(int id)
        {
            var record = await _context.FileRecords.FindAsync(id);
            if (record == null || record.UserId != _userManager.GetUserId(User))
            {
                return NotFound();
            }

            var users = await _userManager.Users.ToListAsync();
            var access = await _context.FileAccesses
                .Where(a => a.FileRecordId == id)
                .ToListAsync();

            var model = new AccessControlViewModel
            {
                FileId = id,
                FileName = record.OriginalFileName,
                Users = users.Select(u => new AccessControlUserEntry
                {
                    UserId = u.Id,
                    Email = u.Email ?? string.Empty,
                    AccessLevel = access.FirstOrDefault(a => a.TargetUserId == u.Id)?.AccessLevel
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AccessControl(int fileId, Dictionary<string, string?> levels)
        {
            var record = await _context.FileRecords.FindAsync(fileId);
            if (record == null || record.UserId != _userManager.GetUserId(User))
            {
                return NotFound();
            }

            var existing = await _context.FileAccesses.Where(a => a.FileRecordId == fileId).ToListAsync();
            var existingUsers = existing.Select(a => a.TargetUserId).ToHashSet();
            _context.FileAccesses.RemoveRange(existing);

            var addedUsers = new List<string>();

            foreach (var kvp in levels)
            {
                if (string.IsNullOrEmpty(kvp.Value))
                    continue;

                if (!Enum.TryParse<FileAccessLevel>(kvp.Value, out var level))
                    continue;

                _context.FileAccesses.Add(new Models.FileAccess
                {
                    FileRecordId = fileId,
                    TargetUserId = kvp.Key,
                    AccessLevel = level
                });

                if (!existingUsers.Contains(kvp.Key))
                {
                    addedUsers.Add(kvp.Key);
                }
            }

            await _context.SaveChangesAsync();

            if (addedUsers.Count > 0)
            {
                var ownerId = _userManager.GetUserId(User)!;
                var owner = await _userManager.GetUserAsync(User);
                var ownerEmail = owner?.Email ?? owner?.UserName ?? string.Empty;
                foreach (var uid in addedUsers)
                {
                    await _notifications.SendNotificationAsync(ownerId, uid, $"{ownerEmail} shared file with you");
                }
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var record = await _context.FileRecords.FindAsync(id);
            var userId = _userManager.GetUserId(User);
            if (record == null)
            {
                return NotFound();
            }
            if (record.UserId != userId)
            {
                var level = await GetAccessLevel(id, userId);
                if (level == null || level < FileAccessLevel.Delete)
                {
                    return NotFound();
                }
            }
            var path = Path.Combine(_environment.WebRootPath, "uploads", record.StoredFileName);
            if (System.IO.File.Exists(path))
            {
                System.IO.File.Delete(path);
            }

            var versions = await _context.FileVersions.Where(v => v.FileRecordId == id).ToListAsync();
            foreach (var v in versions)
            {
                var vp = Path.Combine(_environment.WebRootPath, "uploads", v.StoredFileName);
                if (System.IO.File.Exists(vp))
                {
                    System.IO.File.Delete(vp);
                }
            }

            _context.FileVersions.RemoveRange(versions);
            var accesses = await _context.FileAccesses.Where(a => a.FileRecordId == id).ToListAsync();
            _context.FileAccesses.RemoveRange(accesses);
            _context.FileRecords.Remove(record);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
