using System.Collections.Generic;
using KarnelTravelGuide.Areas.Identity.Data;

namespace KarnelTravelGuide.Models
{
  public class HomeViewModel
  {
    public List<TouristPoint> TouristPoints { get; set; } = new List<TouristPoint>();
    public List<Package> Packages { get; set; } = new List<Package>();
    public List<KarnelTravelGuideUser> Guiders { get; set; } = new List<KarnelTravelGuideUser>();
    public List<TransportationService> TransportationServices { get; set; } = new List<TransportationService>();
  }
}
