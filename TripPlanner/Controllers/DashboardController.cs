
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Controllers;

[Authorize]
public class DashboardController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager
) : Controller
{
    public async Task<IActionResult> Index(ActivityStatus? status)
    {
        var userId = userManager.GetUserId(User);
        var now = DateTime.Now;

        if (status is not null && !Enum.IsDefined(status.Value))
        {
            status = null;
        }

        var upcomingTrips = await db.Trips
            .Where(t => ((t.OrganizerId == userId || 
                t.Participants.Any(p => p.UserId == userId))) &&
                (t.EndDate >= now.Date))
            .Include(t => t.Organizer)
            .OrderBy(t => t.StartDate)
            .ToListAsync();

        var query = db.Activities
            .Include(a => a.Trip)
            .Where(a => a.AssignedUserId == userId);

        if (status is not null)
        {
            query = query.Where(a => a.Status == status);
        }

        var myActivities = await query
            .OrderBy(a => a.StartDate)
            .ToListAsync();

        var dueSoon = myActivities
            .Where(a => a.Status != ActivityStatus.Finalizata &&
                now.Date <= a.EndDate && a.EndDate <= now.AddDays(7).Date)
            .OrderBy(a => a.EndDate)
            .ToList();
        
        var byStatus = myActivities
            .GroupBy(a => a.Status)
            .ToDictionary(g => g.Key, g => g.ToList());
        
        var model = new DashboardViewModel
        {
            UpcomingTrips = upcomingTrips,
            ActivitiesByStatus = byStatus,
            DueSoon = dueSoon,
            SelectedStatus = status
        };


        return View(model);
    }
}