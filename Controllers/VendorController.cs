using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Models;
using KarnelTravelGuide.Services;

namespace KarnelTravelGuide.Controllers
{
  [Authorize(Roles = "Vendor")]
  public class VendorController : Controller
  {
    private readonly KarnelTravelGuideContext _context;
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly MockPaymentService _paymentService;
    private readonly EmailService _emailService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<VendorController> _logger;

    public VendorController(
        KarnelTravelGuideContext context,
        UserManager<KarnelTravelGuideUser> userManager,
        MockPaymentService paymentService,
        EmailService emailService,
        IWebHostEnvironment environment,
        ILogger<VendorController> logger)
    {
      _context = context ?? throw new ArgumentNullException(nameof(context));
      _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
      _paymentService = paymentService ?? throw new ArgumentNullException(nameof(paymentService));
      _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
      _environment = environment ?? throw new ArgumentNullException(nameof(environment));
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IActionResult> Dashboard()
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated vendor.");
        return RedirectToPage("/Account/Login", new { area = "Identity" });
      }

      var model = new
      {
        Hotels = await _context.Hotels
              .Include(h => h.City)
              .Where(h => h.VendorId == userId)
              .ToListAsync(),
        Restaurants = await _context.Restaurants
              .Include(r => r.City)
              .Where(r => r.VendorId == userId)
              .ToListAsync(),
        Resorts = await _context.Resorts
              .Include(r => r.City)
              .Where(r => r.VendorId == userId)
              .ToListAsync(),
        HotelBookings = await _context.HotelBookings
              .Include(hb => hb.Hotel)
              .ThenInclude(h => h!.City)
              .Include(hb => hb.User)
              .Where(hb => hb.Hotel!.VendorId == userId)
              .ToListAsync(),
        TotalEarnings = await _context.HotelBookings
              .Where(hb => hb.Hotel!.VendorId == userId && hb.Status == HotelBookingStatus.CheckedOut)
              .SumAsync(hb => hb.TotalCost)
      };

      return View(model);
    }

    // Hotel CRUD
    public async Task<IActionResult> CreateHotel()
    {
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateHotel(Hotel model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
          _logger.LogWarning("User ID is null for authenticated vendor.");
          return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        string? imageFileName = null;
        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/hotels/images");
          Directory.CreateDirectory(uploadsFolder);
          imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
        }

        model.Id = Guid.NewGuid();
        model.VendorId = userId;
        model.Image = imageFileName;
        _context.Hotels.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Hotel created successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(model);
    }

    public async Task<IActionResult> EditHotel(Guid id)
    {
      var hotel = await _context.Hotels.FindAsync(id);
      if (hotel == null || hotel.VendorId != _userManager.GetUserId(User))
      {
        _logger.LogWarning("Hotel not found or unauthorized access for ID: {HotelId}", id);
        return NotFound();
      }
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(hotel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditHotel(Hotel model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId) || model.VendorId != userId)
        {
          _logger.LogWarning("Unauthorized attempt to edit hotel {HotelId} by user {UserId}", model.Id, userId);
          return Unauthorized();
        }

        var existingHotel = await _context.Hotels.FindAsync(model.Id);
        if (existingHotel == null)
        {
          _logger.LogWarning("Hotel not found for ID: {HotelId}", model.Id);
          return NotFound();
        }

        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/hotels/images");
          Directory.CreateDirectory(uploadsFolder);
          var imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
          if (!string.IsNullOrEmpty(existingHotel.Image))
          {
            var oldFilePath = Path.Combine(uploadsFolder, existingHotel.Image);
            if (System.IO.File.Exists(oldFilePath))
            {
              System.IO.File.Delete(oldFilePath);
            }
          }
          existingHotel.Image = imageFileName;
        }

        existingHotel.Name = model.Name;
        existingHotel.Description = model.Description;
        existingHotel.CityId = model.CityId;
        existingHotel.PricePerNight = model.PricePerNight;
        existingHotel.Capacity = model.Capacity;

        _context.Update(existingHotel);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Hotel updated successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHotel(Guid id)
    {
      var hotel = await _context.Hotels.FindAsync(id);
      if (hotel == null || hotel.VendorId != _userManager.GetUserId(User))
      {
        _logger.LogWarning("Hotel not found or unauthorized access for ID: {HotelId}", id);
        return NotFound();
      }

      _context.Hotels.Remove(hotel);
      await _context.SaveChangesAsync();
      TempData["Success"] = "Hotel deleted successfully.";
      return RedirectToAction("Dashboard");
    }

    // Restaurant CRUD
    public async Task<IActionResult> CreateRestaurant()
    {
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRestaurant(Restaurant model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
          _logger.LogWarning("User ID is null for authenticated vendor.");
          return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        string? imageFileName = null;
        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/restaurants/images");
          Directory.CreateDirectory(uploadsFolder);
          imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
        }

        model.Id = Guid.NewGuid();
        model.VendorId = userId;
        model.Image = imageFileName;
        _context.Restaurants.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Restaurant created successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(model);
    }

    public async Task<IActionResult> EditRestaurant(Guid id)
    {
      var restaurant = await _context.Restaurants.FindAsync(id);
      if (restaurant == null || restaurant.VendorId != _userManager.GetUserId(User))
      {
        _logger.LogWarning("Restaurant not found or unauthorized access for ID: {RestaurantId}", id);
        return NotFound();
      }
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(restaurant);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRestaurant(Restaurant model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId) || model.VendorId != userId)
        {
          _logger.LogWarning("Unauthorized attempt to edit restaurant {RestaurantId} by user {UserId}", model.Id, userId);
          return Unauthorized();
        }

        var existingRestaurant = await _context.Restaurants.FindAsync(model.Id);
        if (existingRestaurant == null)
        {
          _logger.LogWarning("Restaurant not found for ID: {RestaurantId}", model.Id);
          return NotFound();
        }

        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/restaurants/images");
          Directory.CreateDirectory(uploadsFolder);
          var imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
          existingRestaurant.Image = imageFileName;
        }

        existingRestaurant.Name = model.Name;
        existingRestaurant.Description = model.Description;
        existingRestaurant.CityId = model.CityId;
        existingRestaurant.PriceRange = model.PriceRange;
        existingRestaurant.Cuisine = model.Cuisine;
        existingRestaurant.Rating = model.Rating;

        _context.Update(existingRestaurant);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Restaurant updated successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRestaurant(Guid id)
    {
      var restaurant = await _context.Restaurants.FindAsync(id);
      if (restaurant == null || restaurant.VendorId != _userManager.GetUserId(User))
      {
        _logger.LogWarning("Restaurant not found or unauthorized access for ID: {RestaurantId}", id);
        return NotFound();
      }

      _context.Restaurants.Remove(restaurant);
      await _context.SaveChangesAsync();
      TempData["Success"] = "Restaurant deleted successfully.";
      return RedirectToAction("Dashboard");
    }

    // Resort CRUD
    public async Task<IActionResult> CreateResort()
    {
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateResort(Resort model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
          _logger.LogWarning("User ID is null for authenticated vendor.");
          return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        string? imageFileName = null;
        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/resorts/images");
          Directory.CreateDirectory(uploadsFolder);
          imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
        }

        model.Id = Guid.NewGuid();
        model.VendorId = userId;
        model.Image = imageFileName;
        _context.Resorts.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Resort created successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(model);
    }

    public async Task<IActionResult> EditResort(Guid id)
    {
      var resort = await _context.Resorts.FindAsync(id);
      if (resort == null || resort.VendorId != _userManager.GetUserId(User))
      {
        _logger.LogWarning("Resort not found or unauthorized access for ID: {ResortId}", id);
        return NotFound();
      }
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(resort);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditResort(Resort model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId) || model.VendorId != userId)
        {
          _logger.LogWarning("Unauthorized attempt to edit resort {ResortId} by user {UserId}", model.Id, userId);
          return Unauthorized();
        }

        var existingResort = await _context.Resorts.FindAsync(model.Id);
        if (existingResort == null)
        {
          _logger.LogWarning("Resort not found for ID: {ResortId}", model.Id);
          return NotFound();
        }

        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/resorts/images");
          Directory.CreateDirectory(uploadsFolder);
          var imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
          existingResort.Image = imageFileName;
        }

        existingResort.Name = model.Name;
        existingResort.Description = model.Description;
        existingResort.CityId = model.CityId;
        existingResort.PricePerNight = model.PricePerNight;
        existingResort.Capacity = model.Capacity;
        existingResort.Rating = model.Rating;

        _context.Update(existingResort);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Resort updated successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteResort(Guid id)
    {
      var resort = await _context.Resorts.FindAsync(id);
      if (resort == null || resort.VendorId != _userManager.GetUserId(User))
      {
        _logger.LogWarning("Resort not found or unauthorized access for ID: {ResortId}", id);
        return NotFound();
      }

      _context.Resorts.Remove(resort);
      await _context.SaveChangesAsync();
      TempData["Success"] = "Resort deleted successfully.";
      return RedirectToAction("Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteHotelBooking(Guid id)
    {
      var booking = await _context.HotelBookings
          .Include(hb => hb.User)
          .Include(hb => hb.Hotel)
          .FirstOrDefaultAsync(hb => hb.Id == id);

      if (booking == null || booking.Hotel == null)
      {
        _logger.LogWarning("Hotel booking not found for ID: {BookingId}", id);
        return NotFound();
      }

      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId) || booking.Hotel.VendorId != userId)
      {
        _logger.LogWarning("Unauthorized attempt to complete hotel booking {BookingId} by user {UserId}", id, userId);
        return Unauthorized();
      }

      if (booking.Status == HotelBookingStatus.CheckedOut)
      {
        TempData["Error"] = "Booking is already checked out.";
        return RedirectToAction("Dashboard");
      }

      booking.Status = HotelBookingStatus.CheckedOut;
      _context.Update(booking);
      await _context.SaveChangesAsync();

      try
      {
        if (booking.User != null && !string.IsNullOrEmpty(booking.User.BankDetails))
        {
          var paymentSuccessful = await _paymentService.ProcessPaymentAsync(booking.User.BankDetails, booking.TotalCost);
          if (paymentSuccessful)
          {
            var vendor = await _userManager.FindByIdAsync(booking.Hotel.VendorId);
            if (vendor != null)
            {
              vendor.TotalEarnings += booking.TotalCost;
              await _userManager.UpdateAsync(vendor);

              if (!string.IsNullOrEmpty(booking.User.Email))
              {
                await _emailService.SendHotelBookingConfirmationAsync(booking.User.Email, booking);
              }
            }
            TempData["Success"] = "Booking checked out and payment processed.";
          }
          else
          {
            // Revert status if payment fails
            booking.Status = HotelBookingStatus.Confirmed;
            await _context.SaveChangesAsync();
            _logger.LogWarning("Payment failed for hotel booking {BookingId}.", id);
            TempData["Error"] = "Payment processing failed. Please try again.";
          }
        }
        else
        {
          // Revert status if user or bank details are missing
          booking.Status = HotelBookingStatus.Confirmed;
          await _context.SaveChangesAsync();
          _logger.LogWarning("User or bank details not found for hotel booking {BookingId}.", id);
          TempData["Error"] = "User or bank details not found.";
        }
      }
      catch (Exception ex)
      {
        // Revert status on exception
        booking.Status = HotelBookingStatus.Confirmed;
        await _context.SaveChangesAsync();
        _logger.LogError(ex, "Failed to process payment or send email for hotel booking {BookingId}.", id);
        TempData["Error"] = "An error occurred while processing the booking. Please try again.";
      }

      return RedirectToAction("Dashboard");
    }
  }
}
