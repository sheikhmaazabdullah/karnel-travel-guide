using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Models;

namespace KarnelTravelGuide.Controllers
{
  public class SearchController : Controller
  {
    private readonly KarnelTravelGuideContext _context;

    public SearchController(KarnelTravelGuideContext context)
    {
      _context = context;
    }

    public async Task<IActionResult> Index(string? query, Guid? countryId, Guid? cityId)
    {
      ViewBag.ActivePage = "Search";
      ViewBag.Countries = await _context.Countries.ToListAsync();
      ViewBag.Cities = await _context.Cities.ToListAsync();

      var hotelsQuery = _context.Hotels
          .Include(h => h.City)
          .ThenInclude(c => c!.Country)
          .AsQueryable();
      var restaurantsQuery = _context.Restaurants
          .Include(r => r.City)
          .ThenInclude(c => c!.Country)
          .AsQueryable();
      var resortsQuery = _context.Resorts
          .Include(r => r.City)
          .ThenInclude(c => c!.Country)
          .AsQueryable();
      var packagesQuery = _context.Packages
          .Include(p => p.PackageTouristPoints)
          .ThenInclude(pt => pt.TouristPoint)
          .ThenInclude(tp => tp!.City)
          .ThenInclude(c => c!.Country)
          .AsQueryable();
      var touristPointsQuery = _context.TouristPoints
          .Include(tp => tp.City)
          .ThenInclude(c => c!.Country)
          .AsQueryable();
      var transportationServicesQuery = _context.TransportationServices
          .Include(ts => ts.City)
          .ThenInclude(c => c!.Country)
          .Include(ts => ts.Guider)
          .AsQueryable();

      if (!string.IsNullOrEmpty(query))
      {
        query = query.ToLower();
        hotelsQuery = hotelsQuery.Where(h => h.Name.ToLower().Contains(query) || (h.City != null && h.City.Name.ToLower().Contains(query)));
        restaurantsQuery = restaurantsQuery.Where(r => r.Name.ToLower().Contains(query) || (r.City != null && r.City.Name.ToLower().Contains(query)));
        resortsQuery = resortsQuery.Where(r => r.Name.ToLower().Contains(query) || (r.City != null && r.City.Name.ToLower().Contains(query)));
        packagesQuery = packagesQuery.Where(p => p.Name.ToLower().Contains(query) ||
            p.PackageTouristPoints.Any(pt => pt.TouristPoint != null && pt.TouristPoint.Name.ToLower().Contains(query)));
        touristPointsQuery = touristPointsQuery.Where(tp => tp.Name.ToLower().Contains(query) || (tp.City != null && tp.City.Name.ToLower().Contains(query)));
        transportationServicesQuery = transportationServicesQuery.Where(ts => ts.Name.ToLower().Contains(query) || (ts.City != null && ts.City.Name.ToLower().Contains(query)));
      }

      if (countryId.HasValue)
      {
        hotelsQuery = hotelsQuery.Where(h => h.City != null && h.City.CountryId == countryId);
        restaurantsQuery = restaurantsQuery.Where(r => r.City != null && r.City.CountryId == countryId);
        resortsQuery = resortsQuery.Where(r => r.City != null && r.City.CountryId == countryId);
        packagesQuery = packagesQuery.Where(p => p.PackageTouristPoints.Any(pt => pt.TouristPoint != null && pt.TouristPoint.City != null && pt.TouristPoint.City.CountryId == countryId));
        touristPointsQuery = touristPointsQuery.Where(tp => tp.City != null && tp.City.CountryId == countryId);
        transportationServicesQuery = transportationServicesQuery.Where(ts => ts.City != null && ts.City.CountryId == countryId);
      }

      if (cityId.HasValue)
      {
        hotelsQuery = hotelsQuery.Where(h => h.CityId == cityId);
        restaurantsQuery = restaurantsQuery.Where(r => r.CityId == cityId);
        resortsQuery = resortsQuery.Where(r => r.CityId == cityId);
        packagesQuery = packagesQuery.Where(p => p.PackageTouristPoints.Any(pt => pt.TouristPoint != null && pt.TouristPoint.CityId == cityId));
        touristPointsQuery = touristPointsQuery.Where(tp => tp.CityId == cityId);
        transportationServicesQuery = transportationServicesQuery.Where(ts => ts.CityId == cityId);
      }

      var model = new SearchViewModel
      {
        Hotels = await hotelsQuery.ToListAsync(),
        Restaurants = await restaurantsQuery.ToListAsync(),
        Resorts = await resortsQuery.ToListAsync(),
        Packages = await packagesQuery.ToListAsync(),
        TouristPoints = await touristPointsQuery.ToListAsync(),
        TransportationServices = await transportationServicesQuery.ToListAsync(),
        Query = query,
        CountryId = countryId,
        CityId = cityId
      };

      return View(model);
    }
  }
}
