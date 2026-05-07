using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KarnelTravelGuide.Areas.Identity.Data;

namespace KarnelTravelGuide.Models
{
  public class Resort
  {
    public Guid Id { get; set; }

    [Required]
    public required string Name { get; set; }

    public string? Image { get; set; }

    [Required]
    public required string Description { get; set; }

    [Required]
    public Guid CityId { get; set; }

    [ForeignKey("CityId")]
    public City? City { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PricePerNight { get; set; }

    [Required]
    public int Capacity { get; set; }

    public int Rating { get; set; }

    [Required]
    public required string VendorId { get; set; }

    [ForeignKey("VendorId")]
    public KarnelTravelGuideUser? Vendor { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  }

  public class ResortBooking
  {
    public Guid Id { get; set; }

    [Required]
    public required string UserId { get; set; }

    [ForeignKey("UserId")]
    public KarnelTravelGuideUser? User { get; set; }

    [Required]
    public Guid ResortId { get; set; }

    [ForeignKey("ResortId")]
    public Resort? Resort { get; set; }

    [Required]
    public DateTime CheckInDate { get; set; }

    [Required]
    public DateTime CheckOutDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalCost { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  }
}
