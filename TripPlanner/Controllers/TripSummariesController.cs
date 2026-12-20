using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Helpers;
using TripPlanner.Models;
using TripPlanner.Services;

namespace TripPlanner.Controllers;

[Authorize]
public class TripSummariesController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    ITripSummaryService summaryService) : Controller
{
    private IActionResult BackToTrip(int tripId)
    {
        return RedirectToAction("Details", "Trips", new { id = tripId }, "rezumat");
    }

    private static string ComputeSourceHash(IEnumerable<Activity> activities)
    {
        var text = string.Join("\n", activities
            .OrderBy(a => a.Id)
            .Select(a => $"{a.Id}|{a.Title}|{a.Description}|{a.Status}|{a.StartDate:O}|{a.EndDate:O}"));

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(int tripId)
    {
        var trip = await db.Trips
            .Include(t => t.Activities)
            .Include(t => t.Summary)
            .FirstOrDefaultAsync(t => t.Id == tripId);

        if (trip is null)
        {
            return NotFound();
        }

        var userId = userManager.GetUserId(User);
        if (!TripAccess.IsOrganizer(trip, userId) && !User.IsInRole("Admin"))
        {
            return NotFound();
        }

        if (!trip.Activities.Any())
        {
            TempData["Error"] = "Adaugă cel puțin o activitate înainte de a genera rezumatul.";
            return BackToTrip(trip.Id);
        }

        var sourceHash = ComputeSourceHash(trip.Activities);
        if (trip.Summary is not null && trip.Summary.SourceHash == sourceHash)
        {
            TempData["Info"] = "Nu există actualizări recente pentru această călătorie.";
            return BackToTrip(trip.Id);
        }

        var result = await summaryService.GenerateSummaryAsync(trip);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "Rezumatul nu a putut fi generat.";
            return BackToTrip(trip.Id);
        }

        trip.Summary ??= new TripSummary { TripId = trip.Id };
        trip.Summary.Content = result.Summary;
        trip.Summary.GeneratedAt = DateTime.UtcNow;
        trip.Summary.SourceHash = sourceHash;
        await db.SaveChangesAsync();

        TempData["Success"] = "Rezumatul călătoriei a fost actualizat.";
        return BackToTrip(trip.Id);
    }
}