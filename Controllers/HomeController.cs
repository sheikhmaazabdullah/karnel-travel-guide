using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Models;
using KarnelTravelGuide.Services;

namespace KarnelTravelGuide.Controllers
{
  public class HomeController : Controller
  {
    private readonly ILogger<HomeController> _logger;
    private readonly KarnelTravelGuideContext _context;
    private readonly EmailService _emailService;
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly IConfiguration _configuration;

    public HomeController(
        ILogger<HomeController> logger,
        KarnelTravelGuideContext context,
        UserManager<KarnelTravelGuideUser> userManager,
        EmailService emailService,
        IConfiguration configuration)
    {
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
      _context = context ?? throw new ArgumentNullException(nameof(context));
      _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
      _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
      _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    private async Task SetViewBagForSearch()
    {
      ViewBag.Countries = await _context.Countries.ToListAsync();
      ViewBag.Cities = await _context.Cities.ToListAsync();
      ViewBag.TouristPoints = await _context.TouristPoints
          .Include(tp => tp.City)
          .ThenInclude(c => c!.Country)
          .Take(6)
          .ToListAsync();
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> LikeTouristPoint(Guid id)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity" });
      }

      var existingLike = await _context.TouristPointLikes
          .FirstOrDefaultAsync(l => l.TouristPointId == id && l.UserId == userId);
      if (existingLike == null)
      {
        _context.TouristPointLikes.Add(new TouristPointLike
        {
          Id = Guid.NewGuid(),
          TouristPointId = id,
          UserId = userId,
          CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
      }
      return RedirectToAction(nameof(Destination));
    }

    public async Task<IActionResult> Index()
    {
      ViewBag.ActivePage = "Home";
      await SetViewBagForSearch();

      var model = new HomeViewModel
      {
        TouristPoints = await _context.TouristPoints
              .Include(tp => tp.City)
              .ThenInclude(c => c!.Country)
              .ToListAsync(),
        Packages = await _context.Packages
              .Include(p => p.PackageTouristPoints)
              .ThenInclude(pt => pt.TouristPoint)
              .ThenInclude(tp => tp!.City)
              .ThenInclude(c => c!.Country)
              .ToListAsync(),
        Guiders = await _context.Users
              .Where(u => u.UserType == "Guider" && u.IsApproved)
              .ToListAsync(),
        TransportationServices = await _context.TransportationServices
              .Include(ts => ts.City)
              .ThenInclude(c => c!.Country)
              .Include(ts => ts.Guider)
              .ToListAsync()
      };

      return View(model);
    }

    public async Task<IActionResult> Privacy()
    {
      ViewBag.ActivePage = "Privacy";
      await SetViewBagForSearch();
      return View();
    }

    public async Task<IActionResult> About()
    {
      ViewBag.ActivePage = "About";
      await SetViewBagForSearch();
      return View();
    }

    public async Task<IActionResult> Hotels()
    {
      ViewBag.ActivePage = "Hotels";
      await SetViewBagForSearch();
      var model = await _context.Hotels
          .Include(h => h.City)
          .ThenInclude(c => c!.Country)
          .ToListAsync();
      return View(model);
    }

    public async Task<IActionResult> Destination()
    {
      ViewBag.ActivePage = "Destination";
      await SetViewBagForSearch();
      var touristPoints = await _context.TouristPoints
          .Include(tp => tp.City)
          .ThenInclude(c => c!.Country)
          .ToListAsync();
      return View(touristPoints);
    }

    public async Task<IActionResult> Restaurants()
    {
      ViewBag.ActivePage = "Restaurants";
      await SetViewBagForSearch();
      var model = await _context.Restaurants
          .Include(r => r.City)
          .ThenInclude(c => c!.Country)
          .ToListAsync();
      return View(model);
    }

    public async Task<IActionResult> Resorts()
    {
      ViewBag.ActivePage = "Resorts";
      await SetViewBagForSearch();
      var model = await _context.Resorts
          .Include(r => r.City)
          .ThenInclude(c => c!.Country)
          .ToListAsync();
      return View(model);
    }

    public async Task<IActionResult> TravelInfo()
    {
      ViewBag.ActivePage = "TravelInfo";
      await SetViewBagForSearch();
      var services = await _context.TransportationServices
          .Include(ts => ts.City)
          .ThenInclude(c => c!.Country)
          .Include(ts => ts.Guider)
          .ToListAsync();
      return View(services);
    }

    public async Task<IActionResult> Packages()
    {
      ViewBag.ActivePage = "Packages";
      await SetViewBagForSearch();
      var model = await _context.Packages
          .Include(p => p.Guider)
          .Include(p => p.PackageTouristPoints)
          .ThenInclude(pt => pt.TouristPoint)
          .ThenInclude(tp => tp!.City)
          .ThenInclude(c => c!.Country)
          .ToListAsync();
      return View(model);
    }

    public async Task<IActionResult> Search()
    {
      ViewBag.ActivePage = "Search";
      await SetViewBagForSearch();
      return RedirectToAction("Index", "Search");
    }

    public IActionResult Contact()
    {
      ViewBag.ActivePage = "Contact";
      ViewBag.Cities = _context.Cities.ToList();
      return View(new ContactViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Contact(ContactViewModel model)
    {
      ViewBag.ActivePage = "Contact";
      ViewBag.Cities = _context.Cities.ToList();

      if (ModelState.IsValid)
      {
        var feedback = new Feedback
        {
          Name = model.Name,
          Email = model.Email,
          Subject = model.Subject,
          Message = model.Message,
          CreatedAt = DateTime.UtcNow
        };
        _context.Feedbacks.Add(feedback);
        await _context.SaveChangesAsync();

        try
        {
          var adminEmail = _configuration["EmailSettings:AdminEmail"] ?? "collabwithmaaz@gmail.com";
          var subject = "New Feedback Submission - KarnelTravelGuide";
          var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>New Feedback Submission</h2>
                            <p>A new feedback has been submitted via the KarnelTravelGuide website.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Name:</strong> {model.Name}</li>
                                <li><strong>Email:</strong> {model.Email}</li>
                                <li><strong>Subject:</strong> {model.Subject}</li>
                                <li><strong>Message:</strong> {model.Message}</li>
                                <li><strong>Submitted At:</strong> {feedback.CreatedAt.ToString("g")}</li>
                            </ul>
                            <p>Please review this feedback and respond as necessary.</p>
                            <p>Best regards,<br/>KarnelTravelGuide System</p>
                        </body>
                        </html>";
          await _emailService.SendEmailAsync(adminEmail, subject, body);
          ViewBag.Success = "Thank you for your feedback! Our team will review it shortly.";
          return View(new ContactViewModel());
        }
        catch (Exception ex)
        {
          _logger.LogError(ex, "Failed to send email for feedback from {Email}", model.Email);
          ModelState.AddModelError("", "Feedback saved, but failed to send email to admin. Please try again later.");
          return View(model);
        }
      }

      return View(model);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> BookHotel(Guid id, HotelBooking model)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("Hotels") });
      }

      var user = await _userManager.FindByIdAsync(userId);
      if (user == null)
      {
        _logger.LogError("User not found for ID: {UserId}", userId);
        return NotFound("User not found.");
      }

      if (string.IsNullOrEmpty(user.BankDetails))
      {
        _logger.LogInformation("User {UserId} attempted to book hotel without bank details.", userId);
        return RedirectToPage("/Account/EditUser", new { area = "Identity", id = userId });
      }

      var hotel = await _context.Hotels.FindAsync(id);
      if (hotel == null)
      {
        _logger.LogWarning("Hotel not found for ID: {HotelId}", id);
        return NotFound();
      }

      model.HotelId = id;
      model.UserId = userId;
      model.Status = HotelBookingStatus.Pending;
      model.CreatedAt = DateTime.UtcNow;
      _context.HotelBookings.Add(model);
      await _context.SaveChangesAsync();

      try
      {
        if (!string.IsNullOrEmpty(user.Email))
        {
          await _emailService.SendHotelBookingConfirmationAsync(user.Email, model);
        }

        var vendor = await _userManager.FindByIdAsync(hotel.VendorId);
        if (vendor != null && !string.IsNullOrEmpty(vendor.Email))
        {
          var subject = "New Hotel Booking - KarnelTravelGuide";
          var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>New Hotel Booking</h2>
                            <p>A new booking has been made for your hotel: {hotel.Name}.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Customer:</strong> {user.FirstName} {user.LastName}</li>
                                <li><strong>Check-In:</strong> {model.CheckInDate.ToString("d")}</li>
                                <li><strong>Check-Out:</strong> {model.CheckOutDate.ToString("d")}</li>
                                <li><strong>Total Cost:</strong> {model.TotalCost.ToString("C")}</li>
                            </ul>
                            <p>Please review this booking in your dashboard.</p>
                            <p>Best regards,<br/>KarnelTravelGuide System</p>
                        </body>
                        </html>";
          await _emailService.SendEmailAsync(vendor.Email, subject, body);
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to send email for hotel booking {BookingId} to user or vendor.", model.Id);
      }

      TempData["Success"] = "Hotel booking request submitted.";
      return RedirectToAction("Hotels");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> BookRestaurant(Guid id, RestaurantBooking model)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("Restaurants") });
      }

      var user = await _userManager.FindByIdAsync(userId);
      if (user == null)
      {
        _logger.LogError("User not found for ID: {UserId}", userId);
        return NotFound("User not found.");
      }

      if (string.IsNullOrEmpty(user.BankDetails))
      {
        _logger.LogInformation("User {UserId} attempted to book restaurant without bank details.", userId);
        return RedirectToPage("/Account/EditUser", new { area = "Identity", id = userId });
      }

      var restaurant = await _context.Restaurants.FindAsync(id);
      if (restaurant == null)
      {
        _logger.LogWarning("Restaurant not found for ID: {RestaurantId}", id);
        return NotFound();
      }

      model.RestaurantId = id;
      model.UserId = userId;
      model.Status = BookingStatus.Pending;
      model.CreatedAt = DateTime.UtcNow;
      _context.RestaurantBookings.Add(model);
      await _context.SaveChangesAsync();

      try
      {
        if (!string.IsNullOrEmpty(user.Email))
        {
          await _emailService.SendRestaurantBookingConfirmationAsync(user.Email, model);
        }

        var vendor = await _userManager.FindByIdAsync(restaurant.VendorId);
        if (vendor != null && !string.IsNullOrEmpty(vendor.Email))
        {
          var subject = "New Restaurant Booking - KarnelTravelGuide";
          var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>New Restaurant Booking</h2>
                            <p>A new booking has been made for your restaurant: {restaurant.Name}.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Customer:</strong> {user.FirstName} {user.LastName}</li>
                                <li><strong>Reservation Date:</strong> {model.ReservationDate.ToString("d")}</li>
                                <li><strong>Guests:</strong> {model.NumberOfGuests}</li>
                                <li><strong>Total Cost:</strong> {model.TotalCost.ToString("C")}</li>
                            </ul>
                            <p>Please review this booking in your dashboard.</p>
                            <p>Best regards,<br/>KarnelTravelGuide System</p>
                        </body>
                        </html>";
          await _emailService.SendEmailAsync(vendor.Email, subject, body);
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to send email for restaurant booking {BookingId} to user or vendor.", model.Id);
      }

      TempData["Success"] = "Restaurant booking request submitted.";
      return RedirectToAction("Restaurants");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> BookResort(Guid id, ResortBooking model)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("Resorts") });
      }

      var user = await _userManager.FindByIdAsync(userId);
      if (user == null)
      {
        _logger.LogError("User not found for ID: {UserId}", userId);
        return NotFound("User not found.");
      }

      if (string.IsNullOrEmpty(user.BankDetails))
      {
        _logger.LogInformation("User {UserId} attempted to book resort without bank details.", userId);
        return RedirectToPage("/Account/EditUser", new { area = "Identity", id = userId });
      }

      var resort = await _context.Resorts.FindAsync(id);
      if (resort == null)
      {
        _logger.LogWarning("Resort not found for ID: {ResortId}", id);
        return NotFound();
      }

      model.ResortId = id;
      model.UserId = userId;
      model.Status = BookingStatus.Pending;
      model.CreatedAt = DateTime.UtcNow;
      _context.ResortBookings.Add(model);
      await _context.SaveChangesAsync();

      try
      {
        if (!string.IsNullOrEmpty(user.Email))
        {
          await _emailService.SendResortBookingConfirmationAsync(user.Email, model);
        }

        var vendor = await _userManager.FindByIdAsync(resort.VendorId);
        if (vendor != null && !string.IsNullOrEmpty(vendor.Email))
        {
          var subject = "New Resort Booking - KarnelTravelGuide";
          var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>New Resort Booking</h2>
                            <p>A new booking has been made for your resort: {resort.Name}.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Customer:</strong> {user.FirstName} {user.LastName}</li>
                                <li><strong>Check-In:</strong> {model.CheckInDate.ToString("d")}</li>
                                <li><strong>Check-Out:</strong> {model.CheckOutDate.ToString("d")}</li>
                                <li><strong>Total Cost:</strong> {model.TotalCost.ToString("C")}</li>
                            </ul>
                            <p>Please review this booking in your dashboard.</p>
                            <p>Best regards,<br/>KarnelTravelGuide System</p>
                        </body>
                        </html>";
          await _emailService.SendEmailAsync(vendor.Email, subject, body);
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to send email for resort booking {BookingId} to user or vendor.", model.Id);
      }

      TempData["Success"] = "Resort booking request submitted.";
      return RedirectToAction("Resorts");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
      return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
  }
}
