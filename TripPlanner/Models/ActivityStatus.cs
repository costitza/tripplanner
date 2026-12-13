using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public enum ActivityStatus 
{
    [Display(Name = "De facut")]
    DeFacut, 

    [Display(Name = "In desfasurare")]
    InDesfasurare, 

    [Display(Name = "Finalizata")]
    Finalizata
}

