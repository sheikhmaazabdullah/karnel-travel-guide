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
  public class PackagesController : Controller
  {
    private readonly KarnelTravelGuideContext _context;
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly EmailService _emailService;
    private readonly MockPaymentService _paymentService;
    private readonly ILogger<PackagesController> _logger;

    public PackagesController(
        KarnelTravelGuideContext context,
        UserManager<KarnelTravelGuideUser> userManager,
        EmailService emailService,
        MockPaymentService paymentService,
        ILogger<PackagesController> logger)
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

      ViewBag.Hotels = await _context.Hotels
          .Include(h => h.City)
          .ToListAsync();

      return View(package);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BookPackage(Guid id)
    {
      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId))
      {
        _logger.LogWarning("User ID is null for authenticated user.");
        return RedirectToPage("/Account/Login", new { area = "Identity", returnUrl = Url.Action("Details", "Packages", new { id }) });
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

      var model = new Booking
      {
        PackageId = id,
        UserId = userId,
        CheckInDate = DateTime.UtcNow.AddDays(1),
        CheckOutDate = DateTime.UtcNow.AddDays(2),
        TotalCost = package.Price,
        Status = BookingStatus.Pending,
        CreatedAt = DateTime.UtcNow
      };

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
            await _emailService.SendPackageBookingConfirmationAsync(user.Email, model);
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
                                <li><strong>Created At:</strong> {model.CreatedAt:dd MMM yyyy HH:mm}</li>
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
          return RedirectToAction("Details", new { id });
        }
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Failed to process payment or send email for package booking {BookingId}.", model.Id);
        TempData["Error"] = "An error occurred while processing your booking. Please try again.";
        return RedirectToAction("Details", new { id });
      }

      return RedirectToAction("Index", "Home");
    }
  }
}
