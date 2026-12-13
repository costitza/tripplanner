namespace TripPlanner.Models;

public class TripParticipant
{
    // TODO: TripId (int) + navigarea Trip (Trip?)
    // TODO: UserId (string, = string.Empty) + navigarea User (ApplicationUser?)

    public int TripId { get; set; }
    public Trip? Trip { get; set; }

    public string UserId { get; set; }
    public ApplicationUser? User { get; set; } 

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}