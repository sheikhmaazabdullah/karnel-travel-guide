using System;
using System.ComponentModel.DataAnnotations;

namespace KarnelTravelGuide.Models
{
  public class City
  {
    public Guid Id { get; set; }

    [Required(ErrorMessage = "City name is required.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Country is required.")]
    public Guid CountryId { get; set; }

    public virtual Country? Country { get; set; }
    public virtual ICollection<TouristPoint>? TouristPoints { get; set; }
  }
}
