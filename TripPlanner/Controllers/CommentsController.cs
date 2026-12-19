using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Helpers;
using TripPlanner.Models;

namespace TripPlanner.Controllers;

[Authorize]
public class CommentsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    private IActionResult BackToActivity(int activityId)
    {
        return RedirectToAction("Details", "Activities", new { id = activityId }, "comentarii");
    }

    private string? FirstError(string key)
    {
        return ModelState[key]?.Errors.FirstOrDefault()?.ErrorMessage;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int activityId, string? content)
    {
        var activity = await db.Activities
            .Include(a => a.Trip).ThenInclude(t => t!.Participants)
            .FirstOrDefaultAsync(a => a.Id == activityId);

        var userId = userManager.GetUserId(User)!;

        if (activity is null || !TripAccess.IsMember(activity.Trip!, userId))
        {
            return NotFound();
        }

        var comment = new Comment
        {
            Content = content?.Trim() ?? string.Empty,
            ActivityId = activity.Id,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        if (!TryValidateModel(comment))
        {
            TempData["Error"] = FirstError(nameof(Comment.Content)) ?? "Comentariul nu este valid.";
            return BackToActivity(activity.Id);
        }

        db.Comments.Add(comment);
        await db.SaveChangesAsync();

        TempData["Success"] = "Comentariul a fost adăugat.";
        return BackToActivity(activity.Id);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var comment = await db.Comments
            .Include(c => c.Activity)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comment is null || comment.UserId != userManager.GetUserId(User))
        {
            return NotFound();
        }

        return View(comment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string? content)
    {
        var comment = await db.Comments
            .Include(c => c.Activity)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (comment is null || comment.UserId != userManager.GetUserId(User))
        {
            return NotFound();
        }

        comment.Content = content?.Trim() ?? string.Empty;

        if (!TryValidateModel(comment))
        {
            return View(comment);
        }

        comment.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        TempData["Success"] = "Comentariul a fost modificat.";
        return BackToActivity(comment.ActivityId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var comment = await db.Comments.FindAsync(id);

        var isAuthor = comment?.UserId == userManager.GetUserId(User);
        if (comment is null || (!isAuthor && !User.IsInRole("Admin")))
        {
            return NotFound();
        }

        db.Comments.Remove(comment);
        await db.SaveChangesAsync();

        TempData["Success"] = "Comentariul a fost șters.";
        return BackToActivity(comment.ActivityId);
    }
}