using System;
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
  [Authorize]
  public class RestaurantController : Controller
  {
    private readonly KarnelTravelGuideContext _context;
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly EmailService _emailService;
    private readonly MockPaymentService _paymentService;
    private readonly ILogger<RestaurantController> _logger;

    public RestaurantController(
        KarnelTravelGuideContext context,
        UserManager<KarnelTravelGuideUser> userManager,
        EmailService emailService,
        MockPaymentService paymentService,
        ILogger<RestaurantController> logger)
    {
      _context = context ?? throw new ArgumentNullException(nameof(context));
      _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
      _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
      _paymentService = paymentService ?? throw new ArgumentNullException(nameof(paymentService));
      _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(Guid id)
    {
      var restaurant = await _context.Restaurants
          .Include(r => r.City)
          .ThenInclude(c => c!.Country)
          .Include(r => r.Vendor)
          .FirstOrDefaultAsync(r => r.Id == id);

      if (restaurant == null)
      {
        _logger.LogWarning("Restaurant not found for ID: {RestaurantId}", id);
        return NotFound();
      }

      ViewBag.Countries = await _context.Countries.ToListAsync();
      ViewBag.Cities = await _context.Cities.ToListAsync();
      return View(restaurant);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookRestaurant(Guid id)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("Details", "Restaurant", new { id }) });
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

      var model = new RestaurantBooking
      {
        RestaurantId = id,
        UserId = userId,
        ReservationDate = DateTime.UtcNow.AddDays(1),
        NumberOfGuests = 1,
        TotalCost = restaurant.PriceRange,
        Status = BookingStatus.Pending,
        CreatedAt = DateTime.UtcNow
      };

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
                                <li><strong>Customer:</strong> {(user.FirstName != null && user.LastName != null ? $"{user.FirstName} {user.LastName}" : "N/A")}</li>
                                <li><strong>Guests:</strong> {model.NumberOfGuests}</li>
                                <li><strong>Date:</strong> {model.ReservationDate:dd MMM yyyy HH:mm}</li>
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
          return RedirectToAction("Details", new { id });
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for restaurant booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        return RedirectToAction("Details", new { id });
      }

      return RedirectToAction("Index", "Home");
    }
  }
}
