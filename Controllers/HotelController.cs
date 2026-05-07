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
  public class HotelController : Controller
  {
    private readonly KarnelTravelGuideContext _context;
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly EmailService _emailService;
    private readonly MockPaymentService _paymentService;
    private readonly ILogger<HotelController> _logger;

    public HotelController(
        KarnelTravelGuideContext context,
        UserManager<KarnelTravelGuideUser> userManager,
        EmailService emailService,
        MockPaymentService paymentService,
        ILogger<HotelController> logger)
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
      var hotel = await _context.Hotels
          .Include(h => h.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(h => h.Id == id);
      if (hotel == null)
      {
        _logger.LogWarning("Hotel not found for ID: {HotelId}", id);
        return NotFound();
      }
      return View(hotel);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookHotel(Guid id)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("Details", "Hotel", new { id }) });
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

      var checkInDate = DateTime.UtcNow.AddDays(1);
      var checkOutDate = checkInDate.AddDays(1);
      var days = (checkOutDate - checkInDate).Days;

      var model = new HotelBooking
      {
        HotelId = id,
        UserId = userId,
        CheckInDate = checkInDate,
        CheckOutDate = checkOutDate,
        TotalCost = hotel.PricePerNight * days,
        Status = HotelBookingStatus.Pending,
        CreatedAt = DateTime.UtcNow
      };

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
                                <li><strong>Check-In:</strong> {model.CheckInDate:dd MMM yyyy}</li>
                                <li><strong>Check-Out:</strong> {model.CheckOutDate:dd MMM yyyy}</li>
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
          return RedirectToAction("Details", new { id });
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for hotel booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        return RedirectToAction("Details", new { id });
      }

      return RedirectToAction("Index", "Home");
    }
  }
}
