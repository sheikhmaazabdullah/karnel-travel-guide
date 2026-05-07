using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using KarnelTravelGuide.Areas.Identity.Data;

namespace KarnelTravelGuide.Models
{
  public class Package
  {
    public Guid Id { get; set; }
    [Required]
    public required string GuiderId { get; set; }
    [Required]
    public required string Name { get; set; }
    [Required]
    public required string Description { get; set; }
    [Required]
    public int Days { get; set; }
    [Required]
    public int Nights { get; set; }
    [Required]
    public decimal Price { get; set; }
    public string? Image { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public KarnelTravelGuideUser Guider { get; set; } = null!;
    public List<PackageTouristPoint> PackageTouristPoints { get; set; } = new List<PackageTouristPoint>();
    public List<Booking> Bookings { get; set; } = new List<Booking>();
  }
}
