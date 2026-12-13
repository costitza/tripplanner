using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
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

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(Trip trip)
    {
        trip.OrganizerId = _userManager.GetUserId(User)!;

        ModelState.Remove(nameof(Trip.Organizer));
        ModelState.Remove(nameof(Trip.OrganizerId));
  
        if (ModelState.IsValid)
        {
            _context.Add(trip); 
            await _context.SaveChangesAsync();
            TempData["Success"] = "Calatoria a fost creata.";
            return RedirectToAction(nameof(Details), new { id = trip.Id });
        }

        return View(trip);
    }

    
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var trip = await _context.Trips
            .Include(t => t.Organizer)
            .Include(t => t.Participants)
                .ThenInclude(p => p.User)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip is null)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User);
        var isParticipant = trip.Participants.Any(p => p.UserId == userId);

        if (!CanManage(trip) && !isParticipant)
        {
            return Forbid();
        }

        ViewBag.CanManage = CanManage(trip);
        return View(trip);
    }
}