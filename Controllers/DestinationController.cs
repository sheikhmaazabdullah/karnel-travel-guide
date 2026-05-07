using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Models;

namespace KarnelTravelGuide.Controllers
{
  public class DestinationController : Controller
  {
    private readonly KarnelTravelGuideContext _context;

    public DestinationController(KarnelTravelGuideContext context)
    {
      _context = context;
    }

    public async Task<IActionResult> Details(Guid id)
    {
      var touristPoint = await _context.TouristPoints
          .Include(tp => tp.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(tp => tp.Id == id);

      if (touristPoint == null)
      {
        return NotFound();
      }

      ViewBag.Countries = await _context.Countries.ToListAsync();
      ViewBag.Cities = await _context.Cities.ToListAsync();
      return View(touristPoint);
    }
  }
}
