using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KarnelTravelGuide.Models
{
  public class TouristPoint
  {
    [Key]
    public Guid Id { get; set; }

    [Required]
    public required string Name { get; set; }

    public string? Description { get; set; }

    [Required]
    public Guid CityId { get; set; }

    [ForeignKey("CityId")]
    public City? City { get; set; }

    public string? Image { get; set; }

    public List<TouristPointLike> Likes { get; set; } = new List<TouristPointLike>();
  }
}
