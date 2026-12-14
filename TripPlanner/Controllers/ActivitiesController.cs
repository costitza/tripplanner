using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Helpers;

namespace TripPlanner.Controllers;

[Authorize]
public class ActivitiesController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    IWebHostEnvironment env) : Controller
{
    private const long MaxImageSize = 5L * 1024 * 1024;
    private const long MaxVideoSize = 50L * 1024 * 1024;
    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly string[] VideoExtensions = [".mp4", ".webm"];

    private async Task<Trip?> GetOwnTripAsync(int tripId)
    {
        var userId = userManager.GetUserId(User);
        var isAdmin = User.IsInRole("Admin");
        return await db.Trips
            .FirstOrDefaultAsync(t => t.Id == tripId && (isAdmin || t.OrganizerId == userId));
    }

    private async Task<Activity?> GetOwnActivityAsync(int id)
    {
        var userId = userManager.GetUserId(User);
        var isAdmin = User.IsInRole("Admin");
        return await db.Activities
            .Include(a => a.Trip)
            .FirstOrDefaultAsync(a => a.Id == id && (isAdmin || a.Trip!.OrganizerId == userId));
    }

    private async Task<string?> SaveUploadAsync(IFormFile file, MediaType type)
    {
        var isImage = type == MediaType.Image;
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowedExtensions = isImage ? ImageExtensions : VideoExtensions;
        var expectedContentType = isImage ? "image/" : "video/";

        if (!allowedExtensions.Contains(extension) || !file.ContentType.StartsWith(expectedContentType))
        {
            ModelState.AddModelError("mediaFile", isImage
                ? "Imaginea trebuie să fie JPG, PNG sau WEBP."
                : "Video-ul trebuie să fie MP4 sau WEBM.");
            return null;
        }

        if (file.Length > (isImage ? MaxImageSize : MaxVideoSize))
        {
            ModelState.AddModelError("mediaFile", isImage
                ? "Imaginea poate avea cel mult 5 MB."
                : "Video-ul poate avea cel mult 50 MB.");
            return null;
        }

        var folder = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}{extension}";
        await using var stream = System.IO.File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);

        return $"/uploads/{fileName}";
    }

        private void DeleteUploadedFile(string mediaUrl)
    {
        if (!mediaUrl.StartsWith("/uploads/"))
        {
            return;
        }

        var path = Path.Combine(env.WebRootPath, "uploads", Path.GetFileName(mediaUrl));
        if (System.IO.File.Exists(path))
        {
            System.IO.File.Delete(path);
        }
    }

    private async Task<string?> ResolveMediaAsync(
        MediaType type, IFormFile? mediaFile, string? mediaLink, MediaType currentType, string currentUrl)
    {
        var hasCurrentMedia = type == currentType && !string.IsNullOrEmpty(currentUrl);

        if (type == MediaType.Embed)
        {
            if (!string.IsNullOrWhiteSpace(mediaLink))
            {
                var embedUrl = EmbedLink.ToEmbedUrl(mediaLink);
                if (embedUrl is null)
                {
                    ModelState.AddModelError("mediaLink", "Linkul trebuie să fie un video YouTube sau Vimeo valid.");
                }
                return embedUrl;
            }

            if (hasCurrentMedia)
            {
                return currentUrl;
            }

            ModelState.AddModelError("mediaLink", "Adaugă un link YouTube sau Vimeo.");
            return null;
        }

        if (mediaFile is { Length: > 0 })
        {
            return await SaveUploadAsync(mediaFile, type);
        }

        if (hasCurrentMedia)
        {
            return currentUrl;
        }

        ModelState.AddModelError("mediaFile", type == MediaType.Image
            ? "Alege o imagine."
            : "Alege un fișier video.");
        return null;
    }

    public async Task<IActionResult> New(int tripId)
    {
        var trip = await GetOwnTripAsync(tripId);
        if (trip is null)
        {
            return NotFound();
        }

        ViewBag.TripTitle = trip.Title;
        return View(new Activity
        {
            TripId = trip.Id,
            StartDate = trip.StartDate,
            EndDate = trip.StartDate.AddHours(5)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(60L * 1024 * 1024)]
    public async Task<IActionResult> New(
        [Bind("Title,Description,Status,StartDate,EndDate,TripId,MediaType")] Activity activity,
        IFormFile? mediaFile,
        string? mediaLink)
    {
        var trip = await GetOwnTripAsync(activity.TripId);
        if (trip is null)
        {
            return NotFound();
        }

        string? mediaUrl = null;
        if (ModelState.IsValid)
        {
            mediaUrl = await ResolveMediaAsync(activity.MediaType, mediaFile, mediaLink, activity.MediaType, "");
        }

        if (!ModelState.IsValid || mediaUrl is null)
        {
            ViewBag.TripTitle = trip.Title;
            return View(activity);
        }

        activity.MediaUrl = mediaUrl;
        activity.CreatedAt = DateTime.UtcNow;
        db.Activities.Add(activity);
        await db.SaveChangesAsync();

        TempData["Success"] = "Activitatea a fost adăugată.";
        return RedirectToAction("Details", "Trips", new { id = activity.TripId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var activity = await GetOwnActivityAsync(id);
        if (activity is null)
        {
            return NotFound();
        }

        ViewBag.TripTitle = activity.Trip!.Title;
        return View(activity);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(60L * 1024 * 1024)]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Title,Description,Status,StartDate,EndDate,MediaType")] Activity input,
        IFormFile? mediaFile,
        string? mediaLink)
    {
        var activity = await GetOwnActivityAsync(id);
        if (activity is null)
        {
            return NotFound();
        }

        string? mediaUrl = null;
        if (ModelState.IsValid)
        {
            mediaUrl = await ResolveMediaAsync(input.MediaType, mediaFile, mediaLink, activity.MediaType, activity.MediaUrl);
        }

        if (!ModelState.IsValid || mediaUrl is null)
        {
            input.Id = activity.Id;
            input.TripId = activity.TripId;
            input.MediaUrl = activity.MediaUrl;
            ViewBag.TripTitle = activity.Trip!.Title;
            return View(input);
        }

        var oldMediaUrl = activity.MediaUrl;

        activity.Title = input.Title;
        activity.Description = input.Description;
        activity.Status = input.Status;
        activity.StartDate = input.StartDate;
        activity.EndDate = input.EndDate;
        activity.MediaType = input.MediaType;
        activity.MediaUrl = mediaUrl;
        await db.SaveChangesAsync();

        if (oldMediaUrl != mediaUrl)
        {
            DeleteUploadedFile(oldMediaUrl);
        }

        TempData["Success"] = "Activitatea a fost modificată.";
        return RedirectToAction("Details", "Trips", new { id = activity.TripId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var activity = await GetOwnActivityAsync(id);
        if (activity is null)
        {
            return NotFound();
        }

        db.Activities.Remove(activity);
        await db.SaveChangesAsync();
        DeleteUploadedFile(activity.MediaUrl);

        TempData["Success"] = "Activitatea a fost ștearsă.";
        return RedirectToAction("Details", "Trips", new { id = activity.TripId });
    }
}