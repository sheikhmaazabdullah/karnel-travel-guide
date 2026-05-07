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
  [Authorize(Roles = "Guider")]
  public class GuiderController : Controller
  {
    private readonly KarnelTravelGuideContext _context;
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly MockPaymentService _paymentService;
    private readonly EmailService _emailService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<GuiderController> _logger;

    public GuiderController(
        KarnelTravelGuideContext context,
        UserManager<KarnelTravelGuideUser> userManager,
        MockPaymentService paymentService,
        EmailService emailService,
        IWebHostEnvironment environment,
        ILogger<GuiderController> logger)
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
        _logger.LogWarning("User ID is null for authenticated guider.");
        return RedirectToPage("/Account/Login", new { area = "Identity" });
      }

      var model = new
      {
        Packages = await _context.Packages
              .Where(p => p.GuiderId == userId)
              .ToListAsync(),
        TransportationServices = await _context.TransportationServices
              .Where(ts => ts.GuiderId == userId)
              .ToListAsync(),
        TransportationBookings = await _context.TransportationBookings
              .Include(tb => tb.User)
              .Include(tb => tb.TransportationService)
              .Where(tb => tb.GuiderId == userId)
              .ToListAsync(),
        TotalEarnings = await _context.TransportationBookings
              .Where(tb => tb.GuiderId == userId && tb.Status == BookingStatus.Completed)
              .SumAsync(tb => tb.TotalCost) ?? 0m
      };

      return View(model);
    }

    public IActionResult CreatePackage()
    {
      ViewBag.TouristPoints = _context.TouristPoints
          .Include(tp => tp.City)
          .ToList();
      return View(new Package
      {
        GuiderId = _userManager.GetUserId(User) ?? string.Empty,
        Name = string.Empty,
        Description = string.Empty
      });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePackage(Package model, IFormFile? Image, Guid[] selectedTouristPoints)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
          _logger.LogWarning("User ID is null for authenticated guider.");
          return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        string? imageFileName = null;
        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/packages/images");
          Directory.CreateDirectory(uploadsFolder);
          imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
        }

        model.Id = Guid.NewGuid();
        model.GuiderId = userId;
        model.Image = imageFileName;
        model.CreatedAt = DateTime.UtcNow;
        _context.Packages.Add(model);
        await _context.SaveChangesAsync();

        if (selectedTouristPoints != null && selectedTouristPoints.Length > 0)
        {
          foreach (var touristPointId in selectedTouristPoints)
          {
            _context.PackageTouristPoints.Add(new PackageTouristPoint
            {
              PackageId = model.Id,
              TouristPointId = touristPointId
            });
          }
          await _context.SaveChangesAsync();
        }

        TempData["Success"] = "Package created successfully.";
        return RedirectToAction("Dashboard");
      }

      // Ensure model has required properties initialized for re-rendering
      model.GuiderId = model.GuiderId ?? _userManager.GetUserId(User) ?? string.Empty;
      model.Name = model.Name ?? string.Empty;
      model.Description = model.Description ?? string.Empty;

      ViewBag.TouristPoints = _context.TouristPoints
          .Include(tp => tp.City)
          .ToList();
      return View(model);
    }

    public IActionResult AddTouristPoint()
    {
      ViewBag.Cities = _context.Cities.Include(c => c.Country).ToList();
      return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTouristPoint(TouristPoint model, IFormFile? image)
    {
      if (ModelState.IsValid)
      {
        string? imageFileName = null;
        if (image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/touristpoints/images");
          Directory.CreateDirectory(uploadsFolder);
          imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await image.CopyToAsync(fileStream);
          }
        }

        model.Id = Guid.NewGuid();
        model.Image = imageFileName;
        _context.TouristPoints.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Tourist point added successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = _context.Cities.Include(c => c.Country).ToList();
      return View(model);
    }

    public IActionResult CreateTransportationService()
    {
      ViewBag.Cities = _context.Cities
          .Include(c => c.Country)
          .ToList();
      return View(new TransportationService());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTransportationService(TransportationService model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
          _logger.LogWarning("User ID is null for authenticated guider.");
          return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        string? imageFileName = null;
        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/transportationservices/images");
          Directory.CreateDirectory(uploadsFolder);
          imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
        }

        model.Id = Guid.NewGuid();
        model.GuiderId = userId;
        model.Image = imageFileName;
        model.CreatedAt = DateTime.UtcNow;
        _context.TransportationServices.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Transportation service created successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = _context.Cities
          .Include(c => c.Country)
          .ToList();
      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteTransportationBooking(Guid id)
    {
      var booking = await _context.TransportationBookings
          .Include(tb => tb.User)
          .Include(tb => tb.TransportationService)
          .FirstOrDefaultAsync(tb => tb.Id == id);

      if (booking == null)
      {
        _logger.LogWarning("Transportation booking not found for ID: {BookingId}", id);
        return NotFound();
      }

      var userId = _userManager.GetUserId(User);
      if (string.IsNullOrEmpty(userId) || booking.GuiderId != userId)
      {
        _logger.LogWarning("Unauthorized attempt to complete transportation booking {BookingId} by user {UserId}", id, userId);
        return Unauthorized();
      }

      if (booking.Status == BookingStatus.Completed)
      {
        TempData["Error"] = "Booking is already completed.";
        return RedirectToAction("Dashboard");
      }

      booking.Status = BookingStatus.Completed;
      booking.CompletedAt = DateTime.UtcNow;
      _context.Update(booking);

      try
      {
        if (booking.User != null && !string.IsNullOrEmpty(booking.User.BankDetails) && booking.TotalCost.HasValue)
        {
          var paymentSuccessful = await _paymentService.ProcessPaymentAsync(booking.User.BankDetails, booking.TotalCost.Value);
          if (paymentSuccessful)
          {
            var guider = await _userManager.FindByIdAsync(booking.GuiderId);
            if (guider != null)
            {
              guider.TotalEarnings += booking.TotalCost.Value;
              await _userManager.UpdateAsync(guider);

              if (!string.IsNullOrEmpty(booking.User.Email))
              {
                var subject = "Transportation Booking Completed - KarnelTravelGuide";
                var body = $@"
                    <html>
                    <body style='font-family: Arial, sans-serif; color: #333;'>
                        <h2>Transportation Booking Completed</h2>
                        <p>Your booking with {(booking.TransportationService != null ? booking.TransportationService.Name : "N/A")} has been completed.</p>
                        <p><strong>Details:</strong></p>
                        <ul>
                            <li><strong>Service:</strong> {(booking.TransportationService != null ? booking.TransportationService.Name : "N/A")}</li>
                            <li><strong>Start Point:</strong> {(string.IsNullOrEmpty(booking.StartPoint) ? "N/A" : booking.StartPoint)}</li>
                            <li><strong>End Point:</strong> {(string.IsNullOrEmpty(booking.EndPoint) ? "N/A" : booking.EndPoint)}</li>
                            <li><strong>Total Cost:</strong> {(booking.TotalCost.HasValue ? booking.TotalCost.Value.ToString("C") : "N/A")}</li>
                        </ul>
                        <p>Thank you for choosing KarnelTravelGuide!</p>
                        <p>Best regards,<br/>KarnelTravelGuide Team</p>
                    </body>
                    </html>";
                await _emailService.SendEmailAsync(booking.User.Email, subject, body);
              }
            }
            await _context.SaveChangesAsync();
            TempData["Success"] = "Booking completed and payment processed.";
          }
          else
          {
            // Revert status if payment fails
            booking.Status = BookingStatus.Confirmed;
            await _context.SaveChangesAsync();
            _logger.LogWarning("Payment failed for transportation booking {BookingId}.", id);
            TempData["Error"] = "Payment processing failed. Please try again.";
          }
        }
        else
        {
          // Revert status if user, bank details, or total cost are missing
          booking.Status = BookingStatus.Confirmed;
          await _context.SaveChangesAsync();
          _logger.LogWarning("User, bank details, or total cost not found for transportation booking {BookingId}.", id);
          TempData["Error"] = "User, bank details, or total cost not found.";
        }
      }
      catch (Exception ex)
      {
        // Revert status on exception
        booking.Status = BookingStatus.Confirmed;
        await _context.SaveChangesAsync();
        _logger.LogError(ex, "Failed to process payment or send email for transportation booking {BookingId}.", id);
        TempData["Error"] = "An error occurred while processing the booking. Please try again.";
      }

      return RedirectToAction("Dashboard");
    }

    public async Task<IActionResult> EditPackage(Guid id)
    {
      var package = await _context.Packages
          .Include(p => p.PackageTouristPoints)
          .FirstOrDefaultAsync(p => p.Id == id);
      if (package == null || package.GuiderId != _userManager.GetUserId(User))
      {
        _logger.LogWarning("Package not found or unauthorized access for ID: {PackageId}", id);
        return NotFound();
      }
      ViewBag.TouristPoints = await _context.TouristPoints
          .Include(tp => tp.City)
          .ToListAsync();
      ViewBag.SelectedTouristPointIds = package.PackageTouristPoints.Select(ptp => ptp.TouristPointId).ToList();
      return View(package);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPackage(Package model, IFormFile? Image, Guid[] selectedTouristPoints)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId) || model.GuiderId != userId)
        {
          _logger.LogWarning("Unauthorized attempt to edit package {PackageId} by user {UserId}", model.Id, userId);
          return Unauthorized();
        }

        var existingPackage = await _context.Packages
            .Include(p => p.PackageTouristPoints)
            .FirstOrDefaultAsync(p => p.Id == model.Id);
        if (existingPackage == null)
        {
          _logger.LogWarning("Package not found for ID: {PackageId}", model.Id);
          return NotFound();
        }

        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/packages/images");
          Directory.CreateDirectory(uploadsFolder);
          var imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
          existingPackage.Image = imageFileName;
        }

        existingPackage.Name = model.Name;
        existingPackage.Description = model.Description;
        existingPackage.Price = model.Price;
        existingPackage.Days = model.Days;
        existingPackage.Nights = model.Nights;

        var existingTouristPointIds = existingPackage.PackageTouristPoints.Select(ptp => ptp.TouristPointId).ToList();
        var newTouristPointIds = selectedTouristPoints ?? new Guid[0];

        var pointsToRemove = existingPackage.PackageTouristPoints
            .Where(ptp => !newTouristPointIds.Contains(ptp.TouristPointId))
            .ToList();
        _context.PackageTouristPoints.RemoveRange(pointsToRemove);

        foreach (var touristPointId in newTouristPointIds.Where(id => !existingTouristPointIds.Contains(id)))
        {
          _context.PackageTouristPoints.Add(new PackageTouristPoint
          {
            PackageId = model.Id,
            TouristPointId = touristPointId
          });
        }

        _context.Update(existingPackage);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Package updated successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.TouristPoints = await _context.TouristPoints
          .Include(tp => tp.City)
          .ToListAsync();
      ViewBag.SelectedTouristPointIds = selectedTouristPoints?.ToList() ?? new List<Guid>();
      return View(model);
    }

    public async Task<IActionResult> EditTransportationService(Guid id)
    {
      var service = await _context.TransportationServices
          .FirstOrDefaultAsync(ts => ts.Id == id);
      if (service == null || service.GuiderId != _userManager.GetUserId(User))
      {
        _logger.LogWarning("Transportation service not found or unauthorized access for ID: {ServiceId}", id);
        return NotFound();
      }
      ViewBag.Cities = await _context.Cities
          .Include(c => c.Country)
          .ToListAsync();
      return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTransportationService(TransportationService model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId) || model.GuiderId != userId)
        {
          _logger.LogWarning("Unauthorized attempt to edit transportation service {ServiceId} by user {UserId}", model.Id, userId);
          return Unauthorized();
        }

        var existingService = await _context.TransportationServices
            .FirstOrDefaultAsync(ts => ts.Id == model.Id);
        if (existingService == null)
        {
          _logger.LogWarning("Transportation service not found for ID: {ServiceId}", model.Id);
          return NotFound();
        }

        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/transportationservices/images");
          Directory.CreateDirectory(uploadsFolder);
          var imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
          existingService.Image = imageFileName;
        }

        existingService.Name = model.Name;
        existingService.Description = model.Description;
        existingService.RatePerKm = model.RatePerKm;
        existingService.CityId = model.CityId;

        _context.Update(existingService);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Transportation service updated successfully.";
        return RedirectToAction("Dashboard");
      }

      ViewBag.Cities = await _context.Cities
          .Include(c => c.Country)
          .ToListAsync();
      return View(model);
    }
  }
}
