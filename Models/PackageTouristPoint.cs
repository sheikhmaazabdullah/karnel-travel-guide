using System;
using System.ComponentModel.DataAnnotations;

namespace KarnelTravelGuide.Models
{
  public class PackageTouristPoint
  {
    [Required]
    public Guid PackageId { get; set; }

    [Required]
    public Guid TouristPointId { get; set; }

    public Package Package { get; set; } = null!;

    public TouristPoint TouristPoint { get; set; } = null!;
  }
}
