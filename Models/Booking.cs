using KarnelTravelGuide.Areas.Identity.Data;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KarnelTravelGuide.Models
{
  public class Booking
  {
    [Key]
    public Guid Id { get; set; }

    [Required]
    public string UserId { get; set; } = null!;

    [ForeignKey("UserId")]
    public KarnelTravelGuideUser? User { get; set; }

    [Required]
    public Guid PackageId { get; set; }

    [ForeignKey("PackageId")]
    public Package? Package { get; set; }

    public Guid? HotelId { get; set; }

    [ForeignKey("HotelId")]
    public Hotel? Hotel { get; set; }

    public DateTime? CheckInDate { get; set; }

    public DateTime? CheckOutDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    [Required]
    public decimal TotalCost { get; set; }

    public BookingStatus Status { get; set; }
  }
}
