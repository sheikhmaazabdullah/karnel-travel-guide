using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KarnelTravelGuide.Areas.Identity.Data;

namespace KarnelTravelGuide.Models
{
  public class Restaurant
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
    public decimal PriceRange { get; set; }

    [Required]
    public required string Cuisine { get; set; }

    public int Rating { get; set; }

    [Required]
    public required string VendorId { get; set; }

    [ForeignKey("VendorId")]
    public KarnelTravelGuideUser? Vendor { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  }

  public class RestaurantBooking
  {
    public Guid Id { get; set; }

    [Required]
    public required string UserId { get; set; }

    [ForeignKey("UserId")]
    public KarnelTravelGuideUser? User { get; set; }

    [Required]
    public Guid RestaurantId { get; set; }

    [ForeignKey("RestaurantId")]
    public Restaurant? Restaurant { get; set; }

    [Required]
    public DateTime ReservationDate { get; set; }

    [Required]
    public int NumberOfGuests { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalCost { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
  }
}
