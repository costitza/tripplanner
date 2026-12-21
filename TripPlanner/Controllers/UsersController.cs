using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TripPlanner.Data;
using TripPlanner.Models;
using TripPlanner.Helpers;

namespace TripPlanner.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var currentUserId = userManager.GetUserId(User);

        var admins = await userManager.GetUsersInRoleAsync("Admin");
        var adminIds = admins.Select(u => u.Id).ToHashSet();


        var users = await db.Users
            .OrderBy(u => u.FirstName)
            .ToListAsync();

        var model = users.Select(u => new UserListItemViewModel
        {
            Id = u.Id,
            FullName = u.FirstName + " " + u.LastName,
            Email = u.Email ?? string.Empty,
            IsAdmin = adminIds.Contains(u.Id),
            IsLocked = u.LockoutEnd > DateTimeOffset.UtcNow,
            IsCurrentUser = (u.Id == currentUserId)
        });

        var lst = model.ToList();

        return View(lst);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAdmin(string id)
    {
        var user = await userManager.FindByIdAsync(id);

        if (user is null) return NotFound();

        if (user.Id == userManager.GetUserId(User))
        {
            TempData["Error"] = "Nu îți poți modifica propriul rol.";
            return RedirectToAction("Index");
        }
    
        var isAdmin = await userManager.IsInRoleAsync(user, "Admin");

        IdentityResult result;

        if (isAdmin == true)
        {
            result = await userManager.RemoveFromRoleAsync(user, "Admin");
        }
        else
        {
            result = await userManager.AddToRoleAsync(user, "Admin");
        }

        if (!result.Succeeded)
        {
            TempData["Error"] = "Rolul nu a putut fi modificat.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = isAdmin
            ? "Rolul de administrator a fost revocat."
            : "Utilizatorul este acum administrator.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLocked(string id)
    {
        var user = await userManager.FindByIdAsync(id);

        if (user is null) return NotFound();

        if (user.Id == userManager.GetUserId(User))
        {
            TempData["Error"] = "Nu îți poți bloca propriul cont.";
            return RedirectToAction("Index");
        }

        var isLocked = await userManager.IsLockedOutAsync(user);

        IdentityResult result;
        
        if (isLocked == true)
        {
            result = await userManager.SetLockoutEndDateAsync(user, null);
        }
        else
        {
            result = await userManager.SetLockoutEndDateAsync(user, 
                DateTimeOffset.UtcNow.AddYears(100));
        }

        if (!result.Succeeded)
        {
            TempData["Error"] = "Starea contului nu a putut fi modificată.";
            return RedirectToAction(nameof(Index));
        }

        if (!isLocked)
        {
            await userManager.UpdateSecurityStampAsync(user);
        }

        TempData["Success"] = isLocked
            ? "Contul a fost deblocat."
            : "Contul a fost blocat.";
        return RedirectToAction(nameof(Index));
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await userManager.FindByIdAsync(id);

        if (user is null) return NotFound();

        if (user.Id == userManager.GetUserId(User))
        {
            TempData["Error"] = "Nu îți poți șterge propriul cont.";
            return RedirectToAction("Index");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var comments = await db.Comments
            .Where(c => c.UserId == user.Id)
            .ToListAsync(); 
        db.Comments.RemoveRange(comments);
        await db.SaveChangesAsync();

        var trips = await db.Trips
            .Where(t => t.OrganizerId == user.Id)
            .ToListAsync();
        db.Trips.RemoveRange(trips);
        await db.SaveChangesAsync();

        var result = await userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            TempData["Error"] = "Utilizatorul nu a putut fi șters.";
            return RedirectToAction("Index");
        }
        
        await transaction.CommitAsync();

        TempData["Success"] = "Utilizatorul și datele lui au fost șterse.";
        return RedirectToAction("Index");
    }
}