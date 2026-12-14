using TripPlanner.Models;


namespace TripPlanner.Helpers;

public static class TripAccess
{
    public static bool IsOrganizer(Trip trip, string? userId)
    {
        return !string.IsNullOrEmpty(userId) && trip.OrganizerId == userId;
    }

    public static bool IsMember(Trip trip, string? userId)
    {
        return  IsOrganizer(trip, userId) || 
        (!string.IsNullOrEmpty(userId) && trip.Participants.Any(p => p.UserId == userId));
    }
}