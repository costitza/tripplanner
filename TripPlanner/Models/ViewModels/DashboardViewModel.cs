

namespace TripPlanner.Models;


public class DashboardViewModel
{
    public List<Trip> UpcomingTrips { get; set; } = [];

    public Dictionary<ActivityStatus, List<Activity>> ActivitiesByStatus { get; set; } = [];

    public List<Activity> DueSoon { get; set; } = [];

    public ActivityStatus? SelectedStatus { get; set; }
}