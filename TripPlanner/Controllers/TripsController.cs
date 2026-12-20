using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Helpers;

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
        return TripAccess.IsOrganizer(trip, _userManager.GetUserId(User)) || 
            User.IsInRole("Admin");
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
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Title,Destination,Description,StartDate,EndDate")] Trip trip)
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

    [HttpGet]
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
            .Include(t => t.Activities).ThenInclude(a => a.AssignedUser)
            .Include(t => t.Activities).ThenInclude(a => a.Comments)
            .Include(t => t.Summary)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip is null)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User);

        if (!TripAccess.IsMember(trip, userId) && !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        ViewBag.CanManage = CanManage(trip);
        ViewBag.CurrentUserId = userId;
        return View(trip);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if(id is null)
        {
            return NotFound();
        }


        var trip = await _context.Trips.FindAsync(id);

        if (trip is null)
        {
            return NotFound();
        }

        if (!CanManage(trip))
        {
            return Forbid();
        }


        return View(trip);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Trip input)
    {
        var trip = await _context.Trips.FindAsync(id);

        if(trip is null) return NotFound();

        if (!CanManage(trip))
        {
            return Forbid();
        }

        ModelState.Remove(nameof(Trip.Organizer));
        ModelState.Remove(nameof(Trip.OrganizerId));


        if (ModelState.IsValid)
        {
            trip.Title = input.Title;
            trip.Destination = input.Destination;
            trip.Description = input.Description;
            trip.StartDate = input.StartDate;
            trip.EndDate = input.EndDate;
  
            await _context.SaveChangesAsync();
            TempData["Success"] = "Calatoria a fost actualizata.";
            return RedirectToAction(nameof(Details), new { id = trip.Id });
        }

        input.Id = id;
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if(id is null)
        {
            return NotFound();
        }


        var trip = await _context.Trips
            .Include(t => t.Organizer)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip is null)
        {
            return NotFound();
        }

        if (!CanManage(trip)) return Forbid();

        return View(trip);
    }


    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var trip = await _context.Trips
            .FindAsync(id);

        if(trip is null) return NotFound();

        if (!CanManage(trip)) return Forbid();

        _context.Trips.Remove(trip);

        await _context.SaveChangesAsync();

        TempData["Success"] = "Calatoria a fost stearsa."; 
        return RedirectToAction(nameof(Index));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddParticipant(int id, string email)
    {
        var trip = await _context.Trips
            .Include(t => t.Participants)
            .FirstOrDefaultAsync(t => t.Id == id);


        if (trip is null) return NotFound();

        if (!CanManage(trip)) return Forbid();

        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "Introdu adresa de email a participantului.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var user = await _userManager.FindByEmailAsync(email.Trim());
        if (user is null)
        { 
            TempData["Error"] = "Nu exista niciun utilizator cu acest email.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (TripAccess.IsOrganizer(trip, user.Id))
        {
            TempData["Error"] = "Organizatorul face deja parte din calatorie."; 
            return RedirectToAction(nameof(Details), new { id });
        } 
  
        if (trip.Participants.Any(p => p.UserId == user.Id))
        {
            TempData["Error"] = "Utilizatorul este deja participant.";
            return RedirectToAction(nameof(Details), new { id });
        }

        trip.Participants.Add(new TripParticipant { UserId = user.Id});
        await _context.SaveChangesAsync();

        TempData["Success"] = $"{user.FirstName} {user.LastName} a fost adaugat in calatorie.";
        return RedirectToAction(nameof(Details), new { id });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveParticipant(int id, string userId)
    {
        var trip = await _context.Trips
            .Include(t => t.Participants)
            .Include(t => t.Activities)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (trip is null) return NotFound();

        if (!CanManage(trip)) return Forbid();

        var participant = await _context.TripParticipants.FindAsync(id, userId);

        if (participant is null) return NotFound();

        _context.TripParticipants.Remove(participant);
        foreach (var activity in trip.Activities.Where(a => a.AssignedUserId == userId))
        {
            activity.AssignedUserId = null;
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = "Participantul a fost eliminat.";
        return RedirectToAction(nameof(Details), new { id });
    
    }
}