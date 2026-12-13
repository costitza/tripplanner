using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;

namespace TripPlanner.Controllers;

[Authorize]
public class TripsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public TripsController(ApplicationDbContext c, UserManager<ApplicationUser> u)
    {
        _context = c;
        _userManager = u;
    }

    private bool CanManage(Trip trip)
    {
        return trip.OrganizerId == _userManager.GetUserId(User) || User.IsInRole("Admin");
    }


    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var query = _context.Trips
            .Include(t => t.Organizer)
            .AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            query = query.Where(t => t.OrganizerId == userId
                || t.Participants.Any(p => p.UserId == userId));
        }

        var trips = await query
            .OrderBy(t => t.StartDate)
            .ToListAsync();

        return View(trips);
    }
}