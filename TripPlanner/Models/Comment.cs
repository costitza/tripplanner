using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public class Comment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Comentariul nu poate fi gol.")]
    [StringLength(1000, ErrorMessage = "Comentariul poate avea cel mult 1000 de caractere.")]
    [Display(Name = "Comentariu")]
    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public int ActivityId { get; set; }
    public Activity? Activity { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }
}