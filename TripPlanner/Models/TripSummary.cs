using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public class TripSummary
{
    public int Id { get; set; }

    public int TripId { get; set; }
    public Trip? Trip { get; set; }

    public string Content { get; set; } = string.Empty;

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;

    [StringLength(64)]
    public string SourceHash { get; set; } = string.Empty;
}