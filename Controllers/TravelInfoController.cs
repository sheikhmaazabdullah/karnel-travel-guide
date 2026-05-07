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
  public class TravelInfoController : Controller
  {
    private readonly KarnelTravelGuideContext _context;
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly EmailService _emailService;
    private readonly MockPaymentService _paymentService;
    private readonly ILogger<TravelInfoController> _logger;

    public TravelInfoController(
        KarnelTravelGuideContext context,
        UserManager<KarnelTravelGuideUser> userManager,
        EmailService emailService,
        MockPaymentService paymentService,
        ILogger<TravelInfoController> logger)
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
      var service = await _context.TransportationServices
          .Include(ts => ts.City)
          .ThenInclude(c => c!.Country)
          .Include(ts => ts.Guider)
          .FirstOrDefaultAsync(ts => ts.Id == id);

      if (service == null)
      {
        _logger.LogWarning("Transportation service not found for ID: {TransportationId}", id);
        return NotFound();
      }

      ViewBag.ActivePage = "TravelInfo";
      return View(service);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookTransportation(Guid id)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("Details", "TravelInfo", new { id }) });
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

      var service = await _context.TransportationServices.FindAsync(id);
      if (service == null)
      {
        _logger.LogWarning("Transportation service not found for ID: {TransportationId}", id);
        return NotFound();
      }

      var model = new TransportationBooking
      {
        TransportationServiceId = id,
        UserId = userId,
        GuiderId = service.GuiderId,
        StartPoint = "TBD",
        EndPoint = "TBD",
        TotalCost = service.RatePerKm,
        Status = BookingStatus.Pending,
        CreatedAt = DateTime.UtcNow
      };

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
            await _emailService.SendTransportationBookingConfirmationAsync(user.Email, model);
          }

          var guider = await _userManager.FindByIdAsync(service.GuiderId);
          if (guider != null && !string.IsNullOrEmpty(guider.Email))
          {
            var subject = "New Transportation Booking - KarnelTravelGuide";
            var body = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; color: #333;'>
                            <h2>New Transportation Booking</h2>
                            <p>A new booking has been made for your transportation service: {service.Name}.</p>
                            <p><strong>Details:</strong></p>
                            <ul>
                                <li><strong>Customer:</strong> {(user.FirstName != null && user.LastName != null ? $"{user.FirstName} {user.LastName}" : "N/A")}</li>
                                <li><strong>Start Point:</strong> {model.StartPoint}</li>
                                <li><strong>End Point:</strong> {model.EndPoint}</li>
                                <li><strong>Total Cost:</strong> {(model.TotalCost.HasValue ? model.TotalCost.Value.ToString("C") : "N/A")}</li>
                                <li><strong>Created At:</strong> {model.CreatedAt:dd MMM yyyy HH:mm}</li>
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
          return RedirectToAction("Details", new { id });
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for transportation booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        return RedirectToAction("Details", new { id });
      }

      return RedirectToAction("Index", "Home");
    }
  }
}
