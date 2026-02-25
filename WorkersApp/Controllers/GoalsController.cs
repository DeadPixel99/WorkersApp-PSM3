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
    public class GoalsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly NotificationService _notifications;

        public GoalsController(ApplicationDbContext context, UserManager<IdentityUser> userManager, NotificationService notifications)
        {
            _context = context;
            _userManager = userManager;
            _notifications = notifications;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var goals = await _context.Goals
                .Include(g => g.Reviewer)
                .Where(g => g.UserId == userId)
                .ToListAsync();

            var reviewGoals = await _context.Goals
                .Where(g => g.ReviewerId == userId)
                .ToListAsync();
            var reviewCount = reviewGoals.Count(g =>
                (g.TargetValue == 0 ? 0 : (g.CurrentValue - g.StartValue) / (g.TargetValue - g.StartValue) * 100) >= 100 &&
                g.Rating == null);
            ViewBag.ReviewCount = reviewCount;

            return View(goals);
        }

        public async Task<IActionResult> ReviewList()
        {
            var userId = _userManager.GetUserId(User);
            var goals = await _context.Goals
                .Include(g => g.User)
                .Where(g => g.ReviewerId == userId)
                .ToListAsync();

            goals = goals
                .OrderByDescending(g =>
                    (g.TargetValue == 0 ? 0 : (g.CurrentValue - g.StartValue) / (g.TargetValue - g.StartValue) * 100) >= 100 && g.Rating == null)
                .ThenBy(g => g.Title)
                .ToList();

            return View(goals);
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewData["UserList"] = new SelectList(_userManager.Users, "Id", "UserName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Goal model)
        {
            model.UserId = _userManager.GetUserId(User)!;
            ModelState.Remove(nameof(Goal.User));
            ModelState.Remove(nameof(Goal.Reviewer));

            if (ModelState.IsValid)
            {
                model.CreatedAt = DateTime.UtcNow;
                _context.Goals.Add(model);
                await _context.SaveChangesAsync();

                if (!string.IsNullOrEmpty(model.ReviewerId) && model.ReviewerId != _userManager.GetUserId(User))
                {
                    var creator = await _userManager.GetUserAsync(User);
                    var email = creator?.Email ?? creator?.UserName ?? string.Empty;
                    var url = Url.Action("Details", "Goals", new { id = model.Id }, Request.Scheme);
                    await _notifications.SendNotificationAsync(_userManager.GetUserId(User)!, model.ReviewerId!, $"You're assigned as reviewer for {email}'s goal \"{model.Title}\" ({url})");
                }

                return RedirectToAction(nameof(Index));
            }
            ViewData["UserList"] = new SelectList(_userManager.Users, "Id", "UserName", model.ReviewerId);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);
            var goal = await _context.Goals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (goal == null)
                return NotFound();
            var percent = goal.TargetValue == 0 ? 0 : (goal.CurrentValue - goal.StartValue) / (goal.TargetValue - goal.StartValue) * 100;
            if (percent >= 100)
                return Forbid();
            return View(goal);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Goal model)
        {
            var userId = _userManager.GetUserId(User);
            var goal = await _context.Goals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (goal == null)
                return NotFound();

            var percent = goal.TargetValue == 0 ? 0 : (goal.CurrentValue - goal.StartValue) / (goal.TargetValue - goal.StartValue) * 100;
            if (percent >= 100)
                return Forbid();

            ModelState.Remove(nameof(Goal.User));
            ModelState.Remove(nameof(Goal.Reviewer));
            if (ModelState.IsValid)
            {
                goal.Title = model.Title;
                goal.Description = model.Description;
                goal.TargetValue = model.TargetValue;
                goal.CurrentValue = model.CurrentValue;
                goal.Unit = model.Unit;
                goal.DueDate = model.DueDate;
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User);
            var goal = await _context.Goals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (goal == null)
                return NotFound();
            return View(goal);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = _userManager.GetUserId(User);
            var goal = await _context.Goals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (goal == null)
                return NotFound();
            _context.Goals.Remove(goal);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSubGoal(int id, string description)
        {
            var userId = _userManager.GetUserId(User);
            var goal = await _context.Goals.FirstOrDefaultAsync(g => g.Id == id && g.UserId == userId);
            if (goal == null)
                return NotFound();

            var percent = goal.TargetValue == 0 ? 0 : (goal.CurrentValue - goal.StartValue) / (goal.TargetValue - goal.StartValue) * 100;
            if (percent >= 100)
                return Forbid();

            if (string.IsNullOrWhiteSpace(description))
                return RedirectToAction(nameof(Details), new { id });

            var order = await _context.SubGoals.Where(sg => sg.GoalId == id).CountAsync();
            _context.SubGoals.Add(new SubGoal { GoalId = id, Description = description, Order = order });
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteSubGoal(int id)
        {
            var sub = await _context.SubGoals.Include(s => s.Goal).FirstOrDefaultAsync(s => s.Id == id);
            if (sub == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var goal = sub.Goal;
            var percent = goal.TargetValue == 0 ? 0 : (goal.CurrentValue - goal.StartValue) / (goal.TargetValue - goal.StartValue) * 100;
            if (goal.UserId != userId || percent >= 100)
                return Forbid();

            sub.IsDone = true;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = goal.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSubGoal(int id)
        {
            var sub = await _context.SubGoals.Include(s => s.Goal).FirstOrDefaultAsync(s => s.Id == id);
            if (sub == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var goal = sub.Goal;
            var percent = goal.TargetValue == 0 ? 0 : (goal.CurrentValue - goal.StartValue) / (goal.TargetValue - goal.StartValue) * 100;
            if (goal.UserId != userId || percent >= 100 || sub.IsDone)
                return Forbid();

            _context.SubGoals.Remove(sub);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = goal.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSubGoalFeedback(int id, string feedback, int rating)
        {
            var sub = await _context.SubGoals.Include(s => s.Goal).FirstOrDefaultAsync(s => s.Id == id);
            if (sub == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var goal = sub.Goal;
            var percent = goal.TargetValue == 0 ? 0 : (goal.CurrentValue - goal.StartValue) / (goal.TargetValue - goal.StartValue) * 100;
            if (goal.ReviewerId != userId || !sub.IsDone || sub.Rating != null || percent >= 100)
                return Forbid();

            sub.Feedback = feedback;
            sub.Rating = rating;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = sub.GoalId });
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            var goal = await _context.Goals
                .Include(g => g.Reviewer)
                .Include(g => g.User)
                .Include(g => g.SubGoals)
                .FirstOrDefaultAsync(g => g.Id == id && (g.UserId == userId || g.ReviewerId == userId));
            if (goal == null)
                return NotFound();
            return View(goal);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFeedback(int id, string feedback, int rating)
        {
            var goal = await _context.Goals.Include(g => g.Reviewer).FirstOrDefaultAsync(g => g.Id == id);
            if (goal == null)
                return NotFound();

            var userId = _userManager.GetUserId(User);
            var percent = goal.TargetValue == 0 ? 0 : (goal.CurrentValue - goal.StartValue) / (goal.TargetValue - goal.StartValue) * 100;
            if (goal.ReviewerId != userId || percent < 100 || goal.Rating != null)
                return Forbid();

            goal.Feedback = feedback;
            goal.Rating = rating;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
