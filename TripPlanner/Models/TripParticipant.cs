namespace TripPlanner.Models;

public class TripParticipant
{

    public int TripId { get; set; }
    public Trip? Trip { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; } 

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}