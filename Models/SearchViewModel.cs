using System;
using System.Collections.Generic;

namespace KarnelTravelGuide.Models
{
  public class SearchViewModel
  {
    public List<Hotel> Hotels { get; set; } = new List<Hotel>();
    public List<Restaurant> Restaurants { get; set; } = new List<Restaurant>();
    public List<Resort> Resorts { get; set; } = new List<Resort>();
    public List<Package> Packages { get; set; } = new List<Package>();
    public List<TouristPoint> TouristPoints { get; set; } = new List<TouristPoint>();
    public List<TransportationService> TransportationServices { get; set; } = new List<TransportationService>();
    public string? Query { get; set; }
    public Guid? CountryId { get; set; }
    public Guid? CityId { get; set; }
  }
}
