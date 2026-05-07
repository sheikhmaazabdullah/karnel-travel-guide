using KarnelTravelGuide.Areas.Identity.Data;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KarnelTravelGuide.Models
{
  public class TransportationService
  {
    public Guid Id { get; set; }
    [Required]
    public string GuiderId { get; set; } = string.Empty;
    public KarnelTravelGuideUser? Guider { get; set; }
    [Required]
    public string Name { get; set; } = string.Empty;
    [Required]
    public string Description { get; set; } = string.Empty;
    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal RatePerKm { get; set; }
    public string? Image { get; set; }
    public Guid? CityId { get; set; } // Added CityId
    public City? City { get; set; } // Added City navigation property
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<TransportationBooking> TransportationBookings { get; set; } = new List<TransportationBooking>();
  }
}
