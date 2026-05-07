using KarnelTravelGuide.Areas.Identity.Data;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KarnelTravelGuide.Models
{
  public enum HotelBookingStatus
  {
    Pending,
    Confirmed,
    CheckedIn,
    CheckedOut,
    Cancelled
  }

  public class Hotel
  {
    public Guid Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string VendorId { get; set; } = string.Empty;

    [ForeignKey("VendorId")]
    public KarnelTravelGuideUser? Vendor { get; set; }

    [Required]
    public Guid CityId { get; set; } // Changed from int to Guid

    [ForeignKey("CityId")]
    public City? City { get; set; }

    public string? Description { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal PricePerNight { get; set; }

    public string? Image { get; set; }

    [Required]
    public int Capacity { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  }

  public class HotelBooking
  {
    public Guid Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey("UserId")]
    public KarnelTravelGuideUser? User { get; set; }

    [Required]
    public Guid HotelId { get; set; }

    [ForeignKey("HotelId")]
    public Hotel? Hotel { get; set; }

    [Required]
    public DateTime CheckInDate { get; set; }

    [Required]
    public DateTime CheckOutDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalCost { get; set; }

    public HotelBookingStatus Status { get; set; } = HotelBookingStatus.Pending;

    [Required]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  }
}
