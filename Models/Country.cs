using System.ComponentModel.DataAnnotations;

namespace KarnelTravelGuide.Models
{
  public class Country
  {
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Country name is required.")]
    public string Name { get; set; } = string.Empty;

    public virtual ICollection<City>? Cities { get; set; }
  }
}
