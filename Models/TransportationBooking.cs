using System;
using System.ComponentModel.DataAnnotations;
using KarnelTravelGuide.Areas.Identity.Data;

namespace KarnelTravelGuide.Models
{
  public class TransportationBooking
  {
    public Guid Id { get; set; }

    [Required]
    public required string UserId { get; set; }

    public KarnelTravelGuideUser? User { get; set; }

    [Required]
    public required string GuiderId { get; set; }

    public KarnelTravelGuideUser? Guider { get; set; }

    [Required]
    public Guid TransportationServiceId { get; set; }

    public TransportationService? TransportationService { get; set; }

    [Required]
    public required string StartPoint { get; set; }

    [Required]
    public required string EndPoint { get; set; }

    public double? DistanceKm { get; set; }

    public decimal? TotalCost { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }
  }
}
