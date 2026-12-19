using System.ComponentModel.DataAnnotations;

namespace TripPlanner.Models;

public class Activity : IValidatableObject 
{
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Titlul este obligatoriu.")]
    [StringLength(150, ErrorMessage = "Titlul poate avea cel mult 150 de caractere.")]
    [Display(Name = "Titlu")]
    public string Title { get; set; } = string.Empty; 

    [Required(ErrorMessage = "Descrierea este obligatorie.")]
    [StringLength(1000, ErrorMessage = "Descrierea poate avea cel mult 1000 de caractere.")]
    [Display(Name = "Descriere")]
    public string Description { get; set;} = string.Empty;

    [Required(ErrorMessage = "Statusul este obligatoriu.")]
    [Display(Name = "Status")]
    public ActivityStatus Status { get; set; } = ActivityStatus.DeFacut;

    [Required(ErrorMessage = "Data de început este obligatorie.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Data de început")]
    public DateTime StartDate { get; set; }

    [Required(ErrorMessage = "Data de finalizare este obligatorie.")]
    [DataType(DataType.DateTime)]
    [Display(Name = "Data de finalizare")]
    public DateTime EndDate { get; set; }

    [Required(ErrorMessage = "Tipul de media este obligatoriu.")]
    [Display(Name = "Tip media")]
    public MediaType MediaType { get; set; } = MediaType.Image;

    [StringLength(500, ErrorMessage = "Adresa media poate avea cel mult 500 de caractere.")]
    [Display(Name = "Media")]
    public string MediaUrl { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int TripId { get; set; }
    public Trip? Trip { get; set; }


    [Display(Name = "Atribuită lui")]
    public string? AssignedUserId { get; set; }
    public ApplicationUser? AssignedUser { get; set; }

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if(EndDate <= StartDate)
        {
            yield return new ValidationResult(
                "Data de finalizare trebuie să fie după data de început.",
                new[] { nameof(EndDate) }
            );
        }
    }
}