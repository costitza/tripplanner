using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public enum MediaType
{
    [Display(Name = "Imagine")]
    Image,

    [Display(Name = "Video încărcat")]
    Video,

    [Display(Name = "Video YouTube / Vimeo")]
    Embed
}