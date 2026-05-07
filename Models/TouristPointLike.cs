using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using KarnelTravelGuide.Areas.Identity.Data;

namespace KarnelTravelGuide.Models
{
  public class TouristPointLike
  {
    [Key]
    public Guid Id { get; set; }

    [Required]
    public Guid TouristPointId { get; set; }

    [ForeignKey("TouristPointId")]
    public TouristPoint? TouristPoint { get; set; }

    [Required]
    public string UserId { get; set; } = null!;

    [ForeignKey("UserId")]
    public KarnelTravelGuideUser? User { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }
  }
}
