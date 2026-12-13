using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Controllers;

[Authorize]
public class ActivitiesController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    private async Task<Trip?> GetOwnTripAsync(int tripId)
    {
        var userId = userManager.GetUserId(User);
        return await db.Trips
            .Include(t => t.Activities)
            .FirstOrDefaultAsync(t => t.Id == tripId && t.OrganizerId == userId);
    }

    private async Task<Activity?> GetOwnActivityAsync(int id)
    {
        var userId = userManager.GetUserId(User);
        return await db.Activities
            .Include(a => a.Trip)
            .FirstOrDefaultAsync(a => a.Id == id && a.Trip!.OrganizerId == userId);
    }

    public async Task<IActionResult> Index(int tripId)
    {
        var trip = await GetOwnTripAsync(tripId);
        if (trip is null)
        {
            return NotFound();
        }

        return View(trip);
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
    public async Task<IActionResult> New([Bind("Title,Description,Status,StartDate,EndDate,TripId")] Activity activity)
    {
        var trip = await GetOwnTripAsync(activity.TripId);
        if (trip is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.TripTitle = trip.Title;
            return View(activity);
        }

        activity.CreatedAt = DateTime.UtcNow;
        db.Activities.Add(activity);
        await db.SaveChangesAsync();

        TempData["Success"] = "Activitatea a fost adăugată.";
        return RedirectToAction(nameof(Index), new { tripId = activity.TripId });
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
    public async Task<IActionResult> Edit(int id, [Bind("Title,Description,Status,StartDate,EndDate")] Activity input)
    {
        var activity = await GetOwnActivityAsync(id);
        if (activity is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            input.Id = activity.Id;
            input.TripId = activity.TripId;
            ViewBag.TripTitle = activity.Trip!.Title;
            return View(input);
        }

        activity.Title = input.Title;
        activity.Description = input.Description;
        activity.Status = input.Status;
        activity.StartDate = input.StartDate;
        activity.EndDate = input.EndDate;
        await db.SaveChangesAsync();

        TempData["Success"] = "Activitatea a fost modificată.";
        return RedirectToAction(nameof(Index), new { tripId = activity.TripId });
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

        TempData["Success"] = "Activitatea a fost ștearsă.";
        return RedirectToAction(nameof(Index), new { tripId = activity.TripId });
    }
}