using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public enum ActivityStatus 
{
    [Display(Name = "De făcut")]
    DeFacut, 

    [Display(Name = "În desfășurare")]
    InDesfasurare, 

    [Display(Name = "Finalizată")]
    Finalizata
}

