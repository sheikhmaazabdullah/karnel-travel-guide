using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Models;
using KarnelTravelGuide.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace KarnelTravelGuide.Controllers
{
  [Authorize(Roles = "Customer")]
  public class UserController : Controller
  {
    private readonly KarnelTravelGuideContext _context;
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly EmailService _emailService;
    private readonly MockPaymentService _paymentService;
    private readonly ILogger<UserController> _logger;

    public UserController(
        KarnelTravelGuideContext context,
        UserManager<KarnelTravelGuideUser> userManager,
        EmailService emailService,
        MockPaymentService paymentService,
        ILogger<UserController> logger)
    {
      _context = context ?? throw new ArgumentNullException(nameof(context));
      _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
      _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
      _paymentService = paymentService ?? throw new ArgumentNullException(nameof(paymentService));
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IActionResult> Dashboard()
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated customer.");
        return RedirectToPage("/Account/Login", new { area = "Identity" });
      }

      var user = await _userManager.FindByIdAsync(userId);
      if (user == null)
      {
        _logger.LogWarning("User not found for ID: {UserId}", userId);
        return NotFound();
      }

      var model = new UserDashboardViewModel
      {
        UserName = user.UserName ?? "Customer",
        Bookings = await _context.Bookings
              .Include(b => b.Package)
              .Include(b => b.Hotel)
              .ThenInclude(h => h!.City)
              .ThenInclude(c => c!.Country)
              .Where(b => b.UserId == userId)
              .Select(b => new BookingDetailsViewModel
              {
                Id = b.Id,
                UserName = user.UserName ?? "Customer",
                Type = "Package",
                Name = b.Package != null ? b.Package.Name : "N/A",
                PackageName = b.Package != null ? b.Package.Name : "N/A",
                HotelName = b.Hotel != null ? b.Hotel.Name : "N/A",
                Location = b.Hotel != null && b.Hotel.City != null && b.Hotel.City.Country != null
                      ? $"{b.Hotel.City.Name}, {b.Hotel.City.Country.Name}"
                      : "N/A",
                CheckInDate = b.CheckInDate,
                CheckOutDate = b.CheckOutDate,
                TotalCost = (decimal)b.TotalCost, // Cast double to decimal
                Status = b.Status.ToString(), // Convert enum to string
                CreatedAt = b.CreatedAt,
                CompletedAt = b.CompletedAt
              })
              .ToListAsync(),
        HotelBookings = await _context.HotelBookings
              .Include(hb => hb.Hotel)
              .ThenInclude(h => h!.City)
              .Where(hb => hb.UserId == userId)
              .Select(hb => new HotelBookingDetailsViewModel
              {
                HotelName = hb.Hotel != null ? hb.Hotel.Name : "N/A",
                CityName = hb.Hotel != null && hb.Hotel.City != null ? hb.Hotel.City.Name : "N/A",
                CheckInDate = hb.CheckInDate,
                CheckOutDate = hb.CheckOutDate,
                TotalCost = (decimal)hb.TotalCost, // Cast double to decimal
                Status = hb.Status.ToString(), // Convert enum to string
                CreatedAt = hb.CreatedAt
              })
              .ToListAsync(),
        TransportationBookings = await _context.TransportationBookings
              .Include(tb => tb.TransportationService)
              .Where(tb => tb.UserId == userId)
              .Select(tb => new TransportationBookingDetailsViewModel
              {
                ServiceName = tb.TransportationService != null ? tb.TransportationService.Name : "N/A",
                StartPoint = tb.StartPoint ?? "N/A",
                EndPoint = tb.EndPoint ?? "N/A",
                DistanceKm = tb.DistanceKm.HasValue ? (decimal)tb.DistanceKm.Value : 0m, // Cast double to decimal
                TotalCost = tb.TotalCost.HasValue ? (decimal)tb.TotalCost.Value : 0m, // Cast double to decimal
                Status = tb.Status.ToString(), // Convert enum to string
                CreatedAt = tb.CreatedAt
              })
              .ToListAsync(),
        RestaurantBookings = await _context.RestaurantBookings
              .Include(rb => rb.Restaurant)
              .ThenInclude(r => r!.City)
              .Where(rb => rb.UserId == userId)
              .Select(rb => new RestaurantBookingDetailsViewModel
              {
                RestaurantName = rb.Restaurant != null ? rb.Restaurant.Name : "N/A",
                CityName = rb.Restaurant != null && rb.Restaurant.City != null ? rb.Restaurant.City.Name : "N/A",
                ReservationDate = rb.ReservationDate,
                NumberOfGuests = rb.NumberOfGuests,
                TotalCost = (decimal)rb.TotalCost, // Cast double to decimal
                Status = rb.Status.ToString(), // Convert enum to string
                CreatedAt = rb.CreatedAt
              })
              .ToListAsync(),
        ResortBookings = await _context.ResortBookings
              .Include(rb => rb.Resort)
              .ThenInclude(r => r!.City)
              .Where(rb => rb.UserId == userId)
              .Select(rb => new ResortBookingDetailsViewModel
              {
                ResortName = rb.Resort != null ? rb.Resort.Name : "N/A",
                CityName = rb.Resort != null && rb.Resort.City != null ? rb.Resort.City.Name : "N/A",
                CheckInDate = rb.CheckInDate,
                CheckOutDate = rb.CheckOutDate,
                TotalCost = (decimal)rb.TotalCost, // Cast double to decimal
                Status = rb.Status.ToString(), // Convert enum to string
                CreatedAt = rb.CreatedAt
              })
              .ToListAsync()
      };

      model.TotalBookings = model.Bookings.Count + model.HotelBookings.Count + model.TransportationBookings.Count + model.RestaurantBookings.Count + model.ResortBookings.Count;

      return View(model);
    }

    public async Task<IActionResult> BookHotel(Guid id)
    {
      var hotel = await _context.Hotels
          .Include(h => h.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(h => h.Id == id);
      if (hotel == null)
      {
        _logger.LogWarning("Hotel not found for ID: {HotelId}", id);
        return NotFound();
      }

      var model = new HotelBooking
      {
        HotelId = id,
        Hotel = hotel,
        UserId = _userManager.GetUserId(User) ?? string.Empty
      };
      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookHotel(Guid id, HotelBooking model)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("BookHotel", new { id }) });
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

      if (!ModelState.IsValid || model.CheckOutDate <= model.CheckInDate)
      {
        ModelState.AddModelError("CheckOutDate", "Check-out date must be after check-in date.");
        model.Hotel = hotel;
        return View(model);
      }

      var days = (model.CheckOutDate - model.CheckInDate).Days;
      model.TotalCost = hotel.PricePerNight * days;
      model.UserId = userId;
      model.Status = HotelBookingStatus.Pending;
      model.CreatedAt = DateTime.UtcNow;

      _context.HotelBookings.Add(model);
      await _context.SaveChangesAsync();

      try
      {
        var paymentSuccessful = await _paymentService.ProcessPaymentAsync(user.BankDetails, model.TotalCost);
        if (paymentSuccessful)
        {
          model.Status = HotelBookingStatus.Confirmed;
          await _context.SaveChangesAsync();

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
                                <li><strong>Customer:</strong> {(user.FirstName != null && user.LastName != null ? $"{user.FirstName} {user.LastName}" : "N/A")}</li>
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

          TempData["Success"] = "Hotel booking confirmed successfully.";
        }
        else
        {
          _logger.LogWarning("Payment failed for hotel booking {BookingId}.", model.Id);
          TempData["Error"] = "Payment processing failed. Please try again.";
          model.Hotel = hotel;
          return View(model);
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for hotel booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        model.Hotel = hotel;
        return View(model);
      }

      return RedirectToAction("Dashboard");
    }

    public async Task<IActionResult> BookPackage(Guid id)
    {
      var package = await _context.Packages
          .Include(p => p.Guider)
          .Include(p => p.PackageTouristPoints)
          .ThenInclude(pt => pt.TouristPoint)
          .ThenInclude(tp => tp!.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(p => p.Id == id);
      if (package == null)
      {
        _logger.LogWarning("Package not found for ID: {PackageId}", id);
        return NotFound();
      }

      var model = new Booking
      {
        PackageId = id,
        Package = package,
        UserId = _userManager.GetUserId(User) ?? string.Empty
      };

      ViewBag.Hotels = await _context.Hotels
          .Include(h => h.City)
          .ToListAsync();

      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookPackage(Guid id, Booking model, Guid? hotelId)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("BookPackage", new { id }) });
      }

      var user = await _userManager.FindByIdAsync(userId);
      if (user == null)
      {
        _logger.LogError("User not found for ID: {UserId}", userId);
        return NotFound("User not found.");
      }

      if (string.IsNullOrEmpty(user.BankDetails))
      {
        _logger.LogInformation("User {UserId} attempted to book package without bank details.", userId);
        return RedirectToPage("/Account/EditUser", new { area = "Identity", id = userId });
      }

      var package = await _context.Packages.FindAsync(id);
      if (package == null)
      {
        _logger.LogWarning("Package not found for ID: {PackageId}", id);
        return NotFound();
      }

      Hotel? hotel = null;
      if (hotelId.HasValue)
      {
        hotel = await _context.Hotels.FindAsync(hotelId);
        if (hotel == null)
        {
          _logger.LogWarning("Hotel not found for ID: {HotelId}", hotelId);
          return NotFound();
        }
      }

      if (hotel != null && (!model.CheckInDate.HasValue || !model.CheckOutDate.HasValue))
      {
        ModelState.AddModelError("", "Check-in and check-out dates are required when selecting a hotel.");
        ViewBag.Hotels = await _context.Hotels.Include(h => h.City).ToListAsync();
        model.Package = package;
        return View(model);
      }

      if (model.CheckInDate.HasValue && model.CheckOutDate.HasValue && model.CheckOutDate <= model.CheckInDate)
      {
        ModelState.AddModelError("CheckOutDate", "Check-out date must be after check-in date.");
        ViewBag.Hotels = await _context.Hotels.Include(h => h.City).ToListAsync();
        model.Package = package;
        return View(model);
      }

      if (!ModelState.IsValid)
      {
        ViewBag.Hotels = await _context.Hotels.Include(h => h.City).ToListAsync();
        model.Package = package;
        return View(model);
      }

      model.TotalCost = package.Price + (hotel != null && model.CheckInDate.HasValue && model.CheckOutDate.HasValue
          ? hotel.PricePerNight * (model.CheckOutDate.Value - model.CheckInDate.Value).Days
          : 0m);
      model.UserId = userId;
      model.HotelId = hotelId;
      model.Status = BookingStatus.Pending;
      model.CreatedAt = DateTime.UtcNow;

      _context.Bookings.Add(model);
      await _context.SaveChangesAsync();

      try
      {
        var paymentSuccessful = await _paymentService.ProcessPaymentAsync(user.BankDetails, model.TotalCost);
        if (paymentSuccessful)
        {
          model.Status = BookingStatus.Confirmed;
          await _context.SaveChangesAsync();

          if (!string.IsNullOrEmpty(user.Email))
          {
            var subject = "Package Booking Confirmed - KarnelTravelGuide";
            var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>Package Booking Confirmed</h2>
                            <p>Your booking for the package {package.Name} has been confirmed.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Package:</strong> {package.Name}</li>
                                <li><strong>Total Cost:</strong> {model.TotalCost.ToString("C")}</li>
                                <li><strong>Check-In:</strong> {(model.CheckInDate.HasValue ? model.CheckInDate.Value.ToString("d") : "N/A")}</li>
                                <li><strong>Check-Out:</strong> {(model.CheckOutDate.HasValue ? model.CheckOutDate.Value.ToString("d") : "N/A")}</li>
                            </ul>
                            <p>Thank you for choosing KarnelTravelGuide!</p>
                            <p>Best regards,<br/>KarnelTravelGuide Team</p>
                        </body>
                        </html>";
            await _emailService.SendEmailAsync(user.Email, subject, body);
          }

          var guider = await _userManager.FindByIdAsync(package.GuiderId);
          if (guider != null && !string.IsNullOrEmpty(guider.Email))
          {
            var subject = "New Package Booking - KarnelTravelGuide";
            var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>New Package Booking</h2>
                            <p>A new booking has been made for your package: {package.Name}.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Customer:</strong> {(user.FirstName != null && user.LastName != null ? $"{user.FirstName} {user.LastName}" : "N/A")}</li>
                                <li><strong>Total Cost:</strong> {model.TotalCost.ToString("C")}</li>
                                <li><strong>Created At:</strong> {model.CreatedAt.ToString("g")}</li>
                            </ul>
                            <p>Please review this booking in your dashboard.</p>
                            <p>Best regards,<br/>KarnelTravelGuide System</p>
                        </body>
                        </html>";
            await _emailService.SendEmailAsync(guider.Email, subject, body);
          }

          TempData["Success"] = "Package booking confirmed successfully.";
        }
        else
        {
          _logger.LogWarning("Payment failed for package booking {BookingId}.", model.Id);
          TempData["Error"] = "Payment processing failed. Please try again.";
          ViewBag.Hotels = await _context.Hotels.Include(h => h.City).ToListAsync();
          model.Package = package;
          return View(model);
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for package booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        ViewBag.Hotels = await _context.Hotels.Include(h => h.City).ToListAsync();
        model.Package = package;
        return View(model);
      }

      return RedirectToAction("Dashboard");
    }

    public async Task<IActionResult> BookRestaurant(Guid id)
    {
      var restaurant = await _context.Restaurants
          .Include(r => r.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(r => r.Id == id);
      if (restaurant == null)
      {
        _logger.LogWarning("Restaurant not found for ID: {RestaurantId}", id);
        return NotFound();
      }

      var model = new RestaurantBooking
      {
        RestaurantId = id,
        Restaurant = restaurant,
        UserId = _userManager.GetUserId(User) ?? string.Empty
      };
      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookRestaurant(Guid id, RestaurantBooking model)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("BookRestaurant", new { id }) });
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

      if (!ModelState.IsValid || model.ReservationDate < DateTime.Now)
      {
        ModelState.AddModelError("ReservationDate", "Reservation date must be in the future.");
        model.Restaurant = restaurant;
        return View(model);
      }

      if (model.NumberOfGuests <= 0)
      {
        ModelState.AddModelError("NumberOfGuests", "Number of guests must be greater than zero.");
        model.Restaurant = restaurant;
        return View(model);
      }

      model.TotalCost = restaurant.PriceRange * model.NumberOfGuests; // Adjust as per your pricing logic
      model.UserId = userId;
      model.Status = BookingStatus.Pending;
      model.CreatedAt = DateTime.UtcNow;

      _context.RestaurantBookings.Add(model);
      await _context.SaveChangesAsync();

      try
      {
        var paymentSuccessful = await _paymentService.ProcessPaymentAsync(user.BankDetails, model.TotalCost);
        if (paymentSuccessful)
        {
          model.Status = BookingStatus.Confirmed;
          await _context.SaveChangesAsync();

          if (!string.IsNullOrEmpty(user.Email))
          {
            var subject = "Restaurant Booking Confirmed - KarnelTravelGuide";
            var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>Restaurant Booking Confirmed</h2>
                            <p>Your reservation at {restaurant.Name} has been confirmed.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Restaurant:</strong> {restaurant.Name}</li>
                                <li><strong>Guests:</strong> {model.NumberOfGuests}</li>
                                <li><strong>Date:</strong> {model.ReservationDate.ToString("g")}</li>
                                <li><strong>Total Cost:</strong> {model.TotalCost.ToString("C")}</li>
                            </ul>
                            <p>Thank you for choosing KarnelTravelGuide!</p>
                            <p>Best regards,<br/>KarnelTravelGuide Team</p>
                        </body>
                        </html>";
            await _emailService.SendEmailAsync(user.Email, subject, body);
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
                                <li><strong>Customer:</strong> {(user.FirstName != null && user.LastName != null ? $"{user.FirstName} {user.LastName}" : "N/A")}</li>
                                <li><strong>Guests:</strong> {model.NumberOfGuests}</li>
                                <li><strong>Date:</strong> {model.ReservationDate.ToString("g")}</li>
                                <li><strong>Total Cost:</strong> {model.TotalCost.ToString("C")}</li>
                            </ul>
                            <p>Please review this booking in your dashboard.</p>
                            <p>Best regards,<br/>KarnelTravelGuide System</p>
                        </body>
                        </html>";
            await _emailService.SendEmailAsync(vendor.Email, subject, body);
          }

          TempData["Success"] = "Restaurant booking confirmed successfully.";
        }
        else
        {
          _logger.LogWarning("Payment failed for restaurant booking {BookingId}.", model.Id);
          TempData["Error"] = "Payment processing failed. Please try again.";
          model.Restaurant = restaurant;
          return View(model);
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for restaurant booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        model.Restaurant = restaurant;
        return View(model);
      }

      return RedirectToAction("Dashboard");
    }

    public async Task<IActionResult> BookResort(Guid id)
    {
      var resort = await _context.Resorts
          .Include(r => r.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(r => r.Id == id);
      if (resort == null)
      {
        _logger.LogWarning("Resort not found for ID: {ResortId}", id);
        return NotFound();
      }

      var model = new ResortBooking
      {
        ResortId = id,
        Resort = resort,
        UserId = _userManager.GetUserId(User) ?? string.Empty
      };
      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookResort(Guid id, ResortBooking model)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("BookResort", new { id }) });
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

      if (!ModelState.IsValid || model.CheckOutDate <= model.CheckInDate)
      {
        ModelState.AddModelError("CheckOutDate", "Check-out date must be after check-in date.");
        model.Resort = resort;
        return View(model);
      }

      var days = (model.CheckOutDate - model.CheckInDate).Days;
      model.TotalCost = resort.PricePerNight * days;
      model.UserId = userId;
      model.Status = BookingStatus.Pending;
      model.CreatedAt = DateTime.UtcNow;

      _context.ResortBookings.Add(model);
      await _context.SaveChangesAsync();

      try
      {
        var paymentSuccessful = await _paymentService.ProcessPaymentAsync(user.BankDetails, model.TotalCost);
        if (paymentSuccessful)
        {
          model.Status = BookingStatus.Confirmed;
          await _context.SaveChangesAsync();

          if (!string.IsNullOrEmpty(user.Email))
          {
            var subject = "Resort Booking Confirmed - KarnelTravelGuide";
            var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>Resort Booking Confirmed</h2>
                            <p>Your booking at {resort.Name} has been confirmed.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Resort:</strong> {resort.Name}</li>
                                <li><strong>Check-In:</strong> {model.CheckInDate.ToString("d")}</li>
                                <li><strong>Check-Out:</strong> {model.CheckOutDate.ToString("d")}</li>
                                <li><strong>Total Cost:</strong> {model.TotalCost.ToString("C")}</li>
                            </ul>
                            <p>Thank you for choosing KarnelTravelGuide!</p>
                            <p>Best regards,<br/>KarnelTravelGuide Team</p>
                        </body>
                        </html>";
            await _emailService.SendEmailAsync(user.Email, subject, body);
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
                                <li><strong>Customer:</strong> {(user.FirstName != null && user.LastName != null ? $"{user.FirstName} {user.LastName}" : "N/A")}</li>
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

          TempData["Success"] = "Resort booking confirmed successfully.";
        }
        else
        {
          _logger.LogWarning("Payment failed for resort booking {BookingId}.", model.Id);
          TempData["Error"] = "Payment processing failed. Please try again.";
          model.Resort = resort;
          return View(model);
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for resort booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        model.Resort = resort;
        return View(model);
      }

      return RedirectToAction("Dashboard");
    }

    public async Task<IActionResult> BookTransportation(Guid id)
    {
      var transportationService = await _context.TransportationServices
          .Include(ts => ts.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(ts => ts.Id == id);
      if (transportationService == null)
      {
        _logger.LogWarning("Transportation service not found for ID: {TransportationId}", id);
        return NotFound();
      }

      var model = new TransportationBooking
      {
        TransportationServiceId = id,
        TransportationService = transportationService,
        UserId = _userManager.GetUserId(User) ?? string.Empty,
        GuiderId = transportationService.GuiderId,
        StartPoint = string.Empty, // Placeholder; update as needed
        EndPoint = string.Empty   // Placeholder; update as needed
      };
      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookTransportation(Guid id, TransportationBooking model)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("BookTransportation", new { id }) });
      }

      var user = await _userManager.FindByIdAsync(userId);
      if (user == null)
      {
        _logger.LogError("User not found for ID: {UserId}", userId);
        return NotFound("User not found.");
      }

      if (string.IsNullOrEmpty(user.BankDetails))
      {
        _logger.LogInformation("User {UserId} attempted to book transportation without bank details.", userId);
        return RedirectToPage("/Account/EditUser", new { area = "Identity", id = userId });
      }

      var transportationService = await _context.TransportationServices.FindAsync(id);
      if (transportationService == null)
      {
        _logger.LogWarning("Transportation service not found for ID: {TransportationId}", id);
        return NotFound();
      }

      if (!ModelState.IsValid || string.IsNullOrEmpty(model.StartPoint) || string.IsNullOrEmpty(model.EndPoint))
      {
        ModelState.AddModelError("", "Start point and end point are required.");
        model.TransportationService = transportationService;
        return View(model);
      }

      model.TotalCost = transportationService.RatePerKm; // Placeholder; adjust as per your pricing logic
      model.UserId = userId;
      model.GuiderId = transportationService.GuiderId;
      model.Status = BookingStatus.Pending;
      model.CreatedAt = DateTime.UtcNow;

      _context.TransportationBookings.Add(model);
      await _context.SaveChangesAsync();

      try
      {
        var paymentSuccessful = await _paymentService.ProcessPaymentAsync(user.BankDetails, model.TotalCost ?? 0m);
        if (paymentSuccessful)
        {
          model.Status = BookingStatus.Confirmed;
          await _context.SaveChangesAsync();

          if (!string.IsNullOrEmpty(user.Email))
          {
            var subject = "Transportation Booking Confirmed - KarnelTravelGuide";
            var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>Transportation Booking Confirmed</h2>
                            <p>Your transportation booking with {transportationService.Name} has been confirmed.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Service:</strong> {transportationService.Name}</li>
                                <li><strong>Start Point:</strong> {model.StartPoint}</li>
                                <li><strong>End Point:</strong> {model.EndPoint}</li>
                                <li><strong>Total Cost:</strong> {(model.TotalCost.HasValue ? model.TotalCost.Value.ToString("C") : "N/A")}</li>
                            </ul>
                            <p>Thank you for choosing KarnelTravelGuide!</p>
                            <p>Best regards,<br/>KarnelTravelGuide Team</p>
                        </body>
                        </html>";
            await _emailService.SendEmailAsync(user.Email, subject, body);
          }

          var guider = await _userManager.FindByIdAsync(transportationService.GuiderId);
          if (guider != null && !string.IsNullOrEmpty(guider.Email))
          {
            var subject = "New Transportation Booking - KarnelTravelGuide";
            var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>New Transportation Booking</h2>
                            <p>A new booking has been made for your transportation service: {transportationService.Name}.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Customer:</strong> {(user.FirstName != null && user.LastName != null ? $"{user.FirstName} {user.LastName}" : "N/A")}</li>
                                <li><strong>Start Point:</strong> {model.StartPoint}</li>
                                <li><strong>End Point:</strong> {model.EndPoint}</li>
                                <li><strong>Total Cost:</strong> {(model.TotalCost.HasValue ? model.TotalCost.Value.ToString("C") : "N/A")}</li>
                                <li><strong>Created At:</strong> {model.CreatedAt.ToString("g")}</li>
                            </ul>
                            <p>Please review this booking in your dashboard.</p>
                            <p>Best regards,<br/>KarnelTravelGuide System</p>
                        </body>
                        </html>";
            await _emailService.SendEmailAsync(guider.Email, subject, body);
          }

          TempData["Success"] = "Transportation booking confirmed successfully.";
        }
        else
        {
          _logger.LogWarning("Payment failed for transportation booking {BookingId}.", model.Id);
          TempData["Error"] = "Payment processing failed. Please try again.";
          model.TransportationService = transportationService;
          return View(model);
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for transportation booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        model.TransportationService = transportationService;
        return View(model);
      }

      return RedirectToAction("Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(Guid id)
    {
      var booking = await _context.Bookings
          .Include(b => b.Package)
          .Include(b => b.Hotel)
          .FirstOrDefaultAsync(b => b.Id == id);

      if (booking == null)
      {
        _logger.LogWarning("Booking not found for ID: {BookingId}", id);
        return NotFound();
      }

      var userId = _userManager.GetUserId(User);
      if (booking.UserId != userId)
      {
        _logger.LogWarning("Unauthorized attempt to cancel booking {BookingId} by user {UserId}", id, userId);
        return Unauthorized();
      }

      if (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed)
      {
        booking.Status = BookingStatus.Cancelled;
        await _context.SaveChangesAsync();

        var user = await _userManager.FindByIdAsync(userId);
        if (user != null && !string.IsNullOrEmpty(user.Email))
        {
          var subject = "Package Booking Cancelled - KarnelTravelGuide";
          var body = $@"
                      <html>
                      <body style='font-family: Arial, sans-serif; color: #333;'>
                          <h2>Package Booking Cancelled</h2>
                          <p>Your booking for the package {(booking.Package != null ? booking.Package.Name : "N/A")} has been cancelled.</p>
                          <p><strong>Details:</strong></p>
                          <ul>
                              <li><strong>Package:</strong> {(booking.Package != null ? booking.Package.Name : "N/A")}</li>
                              <li><strong>Total Cost:</strong> {booking.TotalCost.ToString("C")}</li>
                              <li><strong>Created At:</strong> {booking.CreatedAt.ToString("g")}</li>
                          </ul>
                          <p>If you have any questions, please contact our support team.</p>
                          <p>Best regards,<br/>KarnelTravelGuide Team</p>
                      </body>
                      </html>";
          await _emailService.SendEmailAsync(user.Email, subject, body);
        }

        TempData["Success"] = "Booking cancelled successfully.";
      }
      else
      {
        TempData["Error"] = "Cannot cancel a completed or already cancelled booking.";
      }

      return RedirectToAction("Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelHotelBooking(Guid id)
    {
      var booking = await _context.HotelBookings
          .Include(hb => hb.Hotel)
          .FirstOrDefaultAsync(hb => hb.Id == id);

      if (booking == null)
      {
        _logger.LogWarning("Hotel booking not found for ID: {BookingId}", id);
        return NotFound();
      }

      var userId = _userManager.GetUserId(User);
      if (booking.UserId != userId)
      {
        _logger.LogWarning("Unauthorized attempt to cancel hotel booking {BookingId} by user {UserId}", id, userId);
        return Unauthorized();
      }

      if (booking.Status == HotelBookingStatus.Pending || booking.Status == HotelBookingStatus.Confirmed)
      {
        booking.Status = HotelBookingStatus.Cancelled;
        await _context.SaveChangesAsync();

        var user = await _userManager.FindByIdAsync(userId);
        if (user != null && !string.IsNullOrEmpty(user.Email))
        {
          var subject = "Hotel Booking Cancelled - KarnelTravelGuide";
          var body = $@"
                      <html>
                      <body style='font-family: Arial, sans-serif; color: #333;'>
                          <h2>Hotel Booking Cancelled</h2>
                          <p>Your booking at {(booking.Hotel != null ? booking.Hotel.Name : "N/A")} has been cancelled.</p>
                          <p><strong>Details:</strong></p>
                          <ul>
                              <li><strong>Hotel:</strong> {(booking.Hotel != null ? booking.Hotel.Name : "N/A")}</li>
                              <li><strong>Check-In:</strong> {booking.CheckInDate.ToString("d")}</li>
                              <li><strong>Check-Out:</strong> {booking.CheckOutDate.ToString("d")}</li>
                              <li><strong>Total Cost:</strong> {booking.TotalCost.ToString("C")}</li>
                          </ul>
                          <p>If you have any questions, please contact our support team.</p>
                          <p>Best regards,<br/>KarnelTravelGuide Team</p>
                      </body>
                      </html>";
          await _emailService.SendEmailAsync(user.Email, subject, body);
        }

        TempData["Success"] = "Hotel booking cancelled successfully.";
      }
      else
      {
        TempData["Error"] = "Cannot cancel a completed or already cancelled booking.";
      }

      return RedirectToAction("Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelRestaurantBooking(Guid id)
    {
      var booking = await _context.RestaurantBookings
          .Include(rb => rb.Restaurant)
          .FirstOrDefaultAsync(rb => rb.Id == id);

      if (booking == null)
      {
        _logger.LogWarning("Restaurant booking not found for ID: {BookingId}", id);
        return NotFound();
      }

      var userId = _userManager.GetUserId(User);
      if (booking.UserId != userId)
      {
        _logger.LogWarning("Unauthorized attempt to cancel restaurant booking {BookingId} by user {UserId}", id, userId);
        return Unauthorized();
      }

      if (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed)
      {
        booking.Status = BookingStatus.Cancelled;
        await _context.SaveChangesAsync();

        var user = await _userManager.FindByIdAsync(userId);
        if (user != null && !string.IsNullOrEmpty(user.Email))
        {
          var subject = "Restaurant Booking Cancelled - KarnelTravelGuide";
          var body = $@"
                      <html>
                      <body style='font-family: Arial, sans-serif; color: #333;'>
                          <h2>Restaurant Booking Cancelled</h2>
                          <p>Your reservation at {(booking.Restaurant != null ? booking.Restaurant.Name : "N/A")} has been cancelled.</p>
                          <p><strong>Details:</strong></p>
                          <ul>
                              <li><strong>Restaurant:</strong> {(booking.Restaurant != null ? booking.Restaurant.Name : "N/A")}</li>
                              <li><strong>Guests:</strong> {booking.NumberOfGuests}</li>
                              <li><strong>Date:</strong> {booking.ReservationDate.ToString("g")}</li>
                              <li><strong>Total Cost:</strong> {booking.TotalCost.ToString("C")}</li>
                          </ul>
                          <p>If you have any questions, please contact our support team.</p>
                          <p>Best regards,<br/>KarnelTravelGuide Team</p>
                      </body>
                      </html>";
          await _emailService.SendEmailAsync(user.Email, subject, body);
        }

        TempData["Success"] = "Restaurant booking cancelled successfully.";
      }
      else
      {
        TempData["Error"] = "Cannot cancel a completed or already cancelled booking.";
      }

      return RedirectToAction("Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelResortBooking(Guid id)
    {
      var booking = await _context.ResortBookings
          .Include(rb => rb.Resort)
          .FirstOrDefaultAsync(rb => rb.Id == id);

      if (booking == null)
      {
        _logger.LogWarning("Resort booking not found for ID: {BookingId}", id);
        return NotFound();
      }

      var userId = _userManager.GetUserId(User);
      if (booking.UserId != userId)
      {
        _logger.LogWarning("Unauthorized attempt to cancel resort booking {BookingId} by user {UserId}", id, userId);
        return Unauthorized();
      }

      if (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed)
      {
        booking.Status = BookingStatus.Cancelled;
        await _context.SaveChangesAsync();

        var user = await _userManager.FindByIdAsync(userId);
        if (user != null && !string.IsNullOrEmpty(user.Email))
        {
          var subject = "Resort Booking Cancelled - KarnelTravelGuide";
          var body = $@"
                      <html>
                      <body style='font-family: Arial, sans-serif; color: #333;'>
                          <h2>Resort Booking Cancelled</h2>
                          <p>Your booking at {(booking.Resort != null ? booking.Resort.Name : "N/A")} has been cancelled.</p>
                          <p><strong>Details:</strong></p>
                          <ul>
                              <li><strong>Resort:</strong> {(booking.Resort != null ? booking.Resort.Name : "N/A")}</li>
                              <li><strong>Check-In:</strong> {booking.CheckInDate.ToString("d")}</li>
                              <li><strong>Check-Out:</strong> {booking.CheckOutDate.ToString("d")}</li>
                              <li><strong>Total Cost:</strong> {booking.TotalCost.ToString("C")}</li>
                          </ul>
                          <p>If you have any questions, please contact our support team.</p>
                          <p>Best regards,<br/>KarnelTravelGuide Team</p>
                      </body>
                      </html>";
          await _emailService.SendEmailAsync(user.Email, subject, body);
        }

        TempData["Success"] = "Resort booking cancelled successfully.";
      }
      else
      {
        TempData["Error"] = "Cannot cancel a completed or already cancelled booking.";
      }

      return RedirectToAction("Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelTransportationBooking(Guid id)
    {
      var booking = await _context.TransportationBookings
          .Include(tb => tb.TransportationService)
          .FirstOrDefaultAsync(tb => tb.Id == id);

      if (booking == null)
      {
        _logger.LogWarning("Transportation booking not found for ID: {BookingId}", id);
        return NotFound();
      }

      var userId = _userManager.GetUserId(User);
      if (booking.UserId != userId)
      {
        _logger.LogWarning("Unauthorized attempt to cancel transportation booking {BookingId} by user {UserId}", id, userId);
        return Unauthorized();
      }

      if (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed)
      {
        booking.Status = BookingStatus.Cancelled;
        await _context.SaveChangesAsync();

        var user = await _userManager.FindByIdAsync(userId);
        if (user != null && !string.IsNullOrEmpty(user.Email))
        {
          var subject = "Transportation Booking Cancelled - KarnelTravelGuide";
          var body = $@"
                      <html>
                      <body style='font-family: Arial, sans-serif; color: #333;'>
                          <h2>Transportation Booking Cancelled</h2>
                          <p>Your booking with {(booking.TransportationService != null ? booking.TransportationService.Name : "N/A")} has been cancelled.</p>
                          <p><strong>Details:</strong></p>
                          <ul>
                              <li><strong>Service:</strong> {(booking.TransportationService != null ? booking.TransportationService.Name : "N/A")}</li>
                              <li><strong>Start Point:</strong> {(string.IsNullOrEmpty(booking.StartPoint) ? "N/A" : booking.StartPoint)}</li>
                              <li><strong>End Point:</strong> {(string.IsNullOrEmpty(booking.EndPoint) ? "N/A" : booking.EndPoint)}</li>
                              <li><strong>Total Cost:</strong> {(booking.TotalCost.HasValue ? booking.TotalCost.Value.ToString("C") : "N/A")}</li>
                              <li><strong>Created At:</strong> {booking.CreatedAt.ToString("g")}</li>
                          </ul>
                          <p>If you have any questions, please contact our support team.</p>
                          <p>Best regards,<br/>KarnelTravelGuide Team</p>
                      </body>
                      </html>";
          await _emailService.SendEmailAsync(user.Email, subject, body);
        }

        TempData["Success"] = "Transportation booking cancelled successfully.";
      }
      else
      {
        TempData["Error"] = "Cannot cancel a completed or already cancelled booking.";
      }

      return RedirectToAction("Dashboard");
    }
  }
}
