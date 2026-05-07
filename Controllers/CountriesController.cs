using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KarnelTravelGuide.Controllers
{
  [Route("api/[controller]")]
  [ApiController]
  public class CountriesController : ControllerBase
  {
    private readonly KarnelTravelGuideContext _context;

    public CountriesController(KarnelTravelGuideContext context)
    {
      _context = context;
    }

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<string>>> Search(string term)
    {
      if (string.IsNullOrEmpty(term))
      {
        return Ok(new List<string>());
      }

      var results = await _context.Countries
          .Where(c => c.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
          .Select(c => c.Name)
          .Union(_context.Cities
              .Where(c => c.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
              .Select(c => c.Name))
          .Distinct()
          .Take(10)
          .ToListAsync();

      return Ok(results);
    }
  }
}
