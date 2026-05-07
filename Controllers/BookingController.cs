using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Models;
using System;
using System.Threading.Tasks;

namespace KarnelTravelGuide.Controllers
{
  [Authorize(Roles = "Admin")]
  public class BookingController : Controller
  {
    private readonly KarnelTravelGuideContext _context;

    public BookingController(KarnelTravelGuideContext context)
    {
      _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<IActionResult> Details(Guid id)
    {
      var booking = await _context.Bookings
          .Include(b => b.User)
          .Include(b => b.Package)
          .Include(b => b.Hotel)
          .ThenInclude(h => h!.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(b => b.Id == id);

      if (booking == null)
      {
        return NotFound();
      }

      var model = new BookingDetailsViewModel
      {
        Id = booking.Id,
        UserName = booking.User != null ? $"{booking.User.FirstName} {booking.User.LastName}" : "Unknown",
        Type = "Package",
        Name = booking.Package != null ? booking.Package.Name : "Unknown",
        PackageName = booking.Package != null ? booking.Package.Name : "Unknown",
        HotelName = booking.Hotel != null ? booking.Hotel.Name : "N/A",
        Location = booking.Hotel?.City != null && booking.Hotel.City.Country != null
              ? $"{booking.Hotel.City.Name}, {booking.Hotel.City.Country.Name}"
              : "N/A",
        CheckInDate = booking.CheckInDate,
        CheckOutDate = booking.CheckOutDate,
        TotalCost = (decimal)booking.TotalCost, // Cast double to decimal
        Status = booking.Status.ToString(), // Convert enum to string
        CreatedAt = booking.CreatedAt,
        CompletedAt = booking.CompletedAt
      };

      return View(model);
    }
  }
}
