using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public class Trip : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Titlul este obligatoriu.")]
    [StringLength(150, ErrorMessage = "Titlul poate avea cel mult 150 de caractere.")]
    [Display(Name = "Titlu")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Destinatia este obligatorie.")]
    [StringLength(150, ErrorMessage = "Destinatia poate avea cel mult 150 de caractere.")]
    [Display(Name = "Destinatie")]
    public string Destination { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea este obligatorie.")]
    [StringLength(1000, ErrorMessage = "Descrierea poate avea cel mult 1000 de caractere.")]
    [Display(Name = "Descriere")]
    public string Description { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Data de inceput")]
    public DateTime StartDate { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Data de final")]
    public DateTime EndDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string OrganizerId { get; set; } = string.Empty;
    public ApplicationUser? Organizer { get; set; }

    public ICollection<TripParticipant> Participants { get; set; } = new List<TripParticipant>();

    public ICollection<Activity> Activities { get; set; } = new List<Activity>();

    public TripSummary? Summary { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
        {
            yield return new ValidationResult(
                "Data de sfarsit nu poate fi inaintea datei de inceput.",
                new[] { nameof(EndDate) });
        }
    }
}