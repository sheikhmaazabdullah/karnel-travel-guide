using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Models;
using KarnelTravelGuide.Services;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using System;
using System.Linq;
using System.Collections.Generic;

namespace KarnelTravelGuide.Controllers
{
  [Authorize]
  public class AdminController : Controller
  {
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly EmailService _emailService;
    private readonly KarnelTravelGuideContext _context;
    private readonly IWebHostEnvironment _environment;

    public AdminController(
        UserManager<KarnelTravelGuideUser> userManager,
        EmailService emailService,
        KarnelTravelGuideContext context,
        IWebHostEnvironment environment)
    {
      _userManager = userManager;
      _emailService = emailService;
      _context = context;
      _environment = environment;
    }

    public async Task<IActionResult> Dashboard()
    {
      var user = await _userManager.GetUserAsync(User);
      if (user == null)
      {
        return RedirectToPage("/Account/Login", new { area = "Identity" });
      }

      var roles = await _userManager.GetRolesAsync(user);
      if (!roles.Contains("Admin"))
      {
        if (roles.Contains("Vendor"))
          return RedirectToAction("Dashboard", "Vendor");
        if (roles.Contains("Guider"))
          return RedirectToAction("Dashboard", "Guider");
        if (roles.Contains("Customer"))
          return RedirectToAction("Dashboard", "User");
      }

      var model = new AdminDashboardViewModel
      {
        TotalUsers = await _context.Users.CountAsync(),
        ActiveUsers = await _context.Users.CountAsync(u => u.IsApproved),
        PendingUsers = await _context.Users.CountAsync(u => !u.IsApproved && u.PendingUserType != null),
        TotalBookings = await _context.Bookings.CountAsync(),
        CompletedBookings = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Completed),
        RecentBookings = await _context.Bookings
              .Include(b => b.Package)
              .Include(b => b.User)
              .OrderByDescending(b => b.CreatedAt)
              .Take(5)
              .Select(b => new AdminDashboardViewModel.BookingViewModel
              {
                Id = b.Id,
                Title = b.Package != null ? b.Package.Name : "Unknown Package",
                UserName = b.User != null ? $"{b.User.FirstName} {b.User.LastName}" : "Unknown",
                TotalCost = b.TotalCost,
                Status = b.Status
              })
              .ToListAsync(),
        TotalPackages = await _context.Packages.CountAsync(),
        TotalTouristPoints = await _context.TouristPoints.CountAsync(),
        TotalRevenue = await _context.Bookings.SumAsync(b => b.TotalCost)
      };
      ViewBag.PendingUsersCount = model.PendingUsers;
      return View(model);
    }

    public class InputModel
    {
      public string? Id { get; set; }
      [Required(ErrorMessage = "Email is required.")]
      [EmailAddress(ErrorMessage = "Invalid email address.")]
      [Display(Name = "Email")]
      public string Email { get; set; } = string.Empty;
      [Required(ErrorMessage = "First Name is required.")]
      [Display(Name = "First Name")]
      public string FirstName { get; set; } = string.Empty;
      [Required(ErrorMessage = "Last Name is required.")]
      [Display(Name = "Last Name")]
      public string LastName { get; set; } = string.Empty;
      [Display(Name = "Gender")]
      public string? Gender { get; set; }
      [Required(ErrorMessage = "User Type is required.")]
      [Display(Name = "User Type")]
      public string UserType { get; set; } = string.Empty;
      [Display(Name = "Business Name")]
      public string? BusinessName { get; set; }
      [Display(Name = "Business Type")]
      public string? BusinessType { get; set; }
      [Display(Name = "Website")]
      public string? Website { get; set; }
      [Display(Name = "Profile Picture")]
      public IFormFile? ProfilePicture { get; set; }
      [Display(Name = "Current Profile Picture")]
      public string? CurrentProfilePicture { get; set; }
      [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
      [DataType(DataType.Password)]
      [Display(Name = "Password")]
      public string? Password { get; set; }
      [DataType(DataType.Password)]
      [Display(Name = "Confirm password")]
      [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
      public string? ConfirmPassword { get; set; }
      [Display(Name = "Approve User")]
      public bool IsApproved { get; set; }
    }

    [Authorize(Roles = "Admin")]
    public IActionResult CreateUser() => View(new InputModel());

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(InputModel model)
    {
      if (!ModelState.IsValid) return View(model);

      if (string.IsNullOrEmpty(model.Email))
      {
        ModelState.AddModelError("Email", "Email cannot be empty.");
        return View(model);
      }

      string? profilePictureFileName = null;
      if (model.ProfilePicture != null)
      {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/user/images");
        Directory.CreateDirectory(uploadsFolder);
        profilePictureFileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ProfilePicture.FileName);
        var filePath = Path.Combine(uploadsFolder, profilePictureFileName);
        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
          await model.ProfilePicture.CopyToAsync(fileStream);
        }
      }

      var user = new KarnelTravelGuideUser
      {
        UserName = model.Email,
        Email = model.Email,
        FirstName = model.FirstName,
        LastName = model.LastName,
        Gender = model.Gender ?? string.Empty,
        UserType = model.UserType,
        IsApproved = model.IsApproved,
        BusinessName = model.UserType == "Vendor" ? model.BusinessName : null,
        BusinessType = model.UserType == "Vendor" ? model.BusinessType : null,
        Website = model.UserType == "Vendor" ? model.Website : null,
        ProfilePicture = profilePictureFileName,
        EmailConfirmed = true
      };

      var result = await _userManager.CreateAsync(user, model.Password ?? string.Empty);
      if (result.Succeeded)
      {
        await _userManager.AddToRoleAsync(user, model.UserType);
        if (model.IsApproved && (model.UserType == "Vendor" || model.UserType == "Guider"))
        {
          try
          {
            if (!string.IsNullOrEmpty(user.Email))
            {
              await _emailService.SendApprovalConfirmationEmailAsync(user.Email, user.FirstName);
            }
          }
          catch (ArgumentNullException)
          {
            TempData["Error"] = "Failed to send approval email due to invalid email address.";
          }
        }
        TempData["Success"] = "User created successfully.";
        return RedirectToAction("Users");
      }

      foreach (var error in result.Errors)
      {
        ModelState.AddModelError(string.Empty, error.Description);
      }
      return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditUser(string id)
    {
      if (string.IsNullOrEmpty(id)) return NotFound();

      var user = await _userManager.FindByIdAsync(id);
      if (user == null) return NotFound();

      var model = new InputModel
      {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Gender = user.Gender,
        UserType = user.UserType ?? string.Empty,
        BusinessName = user.BusinessName,
        BusinessType = user.BusinessType,
        Website = user.Website,
        CurrentProfilePicture = user.ProfilePicture,
        IsApproved = user.IsApproved,
        Password = null,
        ConfirmPassword = null
      };

      return View(model);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(InputModel model)
    {
      if (!ModelState.IsValid) return View(model);

      if (string.IsNullOrEmpty(model.Email))
      {
        ModelState.AddModelError("Email", "Email cannot be empty.");
        return View(model);
      }

      var user = await _userManager.FindByIdAsync(model.Id ?? string.Empty);
      if (user == null) return NotFound();

      bool wasApproved = user.IsApproved;
      string? profilePictureFileName = user.ProfilePicture;
      if (model.ProfilePicture != null)
      {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/user/images");
        Directory.CreateDirectory(uploadsFolder);
        profilePictureFileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ProfilePicture.FileName);
        var filePath = Path.Combine(uploadsFolder, profilePictureFileName);
        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
          await model.ProfilePicture.CopyToAsync(fileStream);
        }
        if (!string.IsNullOrEmpty(user.ProfilePicture))
        {
          var oldFilePath = Path.Combine(uploadsFolder, user.ProfilePicture);
          if (System.IO.File.Exists(oldFilePath))
          {
            System.IO.File.Delete(oldFilePath);
          }
        }
      }

      user.Email = model.Email;
      user.UserName = model.Email;
      user.FirstName = model.FirstName;
      user.LastName = model.LastName;
      user.Gender = model.Gender ?? string.Empty;
      user.UserType = model.UserType;
      user.IsApproved = model.IsApproved;
      user.BusinessName = model.UserType == "Vendor" ? model.BusinessName : null;
      user.BusinessType = model.UserType == "Vendor" ? model.BusinessType : null;
      user.Website = model.UserType == "Vendor" ? model.Website : null;
      user.ProfilePicture = profilePictureFileName;

      var result = await _userManager.UpdateAsync(user);
      if (result.Succeeded)
      {
        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, model.UserType);

        if (!wasApproved && model.IsApproved && (model.UserType == "Vendor" || model.UserType == "Guider"))
        {
          try
          {
            if (!string.IsNullOrEmpty(user.Email))
            {
              await _emailService.SendApprovalConfirmationEmailAsync(user.Email, user.FirstName);
            }
          }
          catch (ArgumentNullException)
          {
            TempData["Error"] = "Failed to send approval email due to invalid email address.";
          }
        }

        if (!string.IsNullOrEmpty(model.Password))
        {
          var token = await _userManager.GeneratePasswordResetTokenAsync(user);
          var passwordResult = await _userManager.ResetPasswordAsync(user, token, model.Password);
          if (!passwordResult.Succeeded)
          {
            foreach (var error in passwordResult.Errors)
            {
              ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
          }
        }

        TempData["Success"] = "User updated successfully.";
        return RedirectToAction("Users");
      }

      foreach (var error in result.Errors)
      {
        ModelState.AddModelError(string.Empty, error.Description);
      }
      return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Users()
    {
      var users = await _context.Users.ToListAsync();
      return View(users);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ViewUser(string id)
    {
      var user = await _context.Users.FindAsync(id);
      if (user == null) return NotFound();
      return View(user);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string id)
    {
      var user = await _userManager.FindByIdAsync(id);
      if (user == null) return NotFound();

      // Check for dependencies
      var hasTransportationBookingsAsUser = await _context.TransportationBookings.AnyAsync(tb => tb.UserId == id);
      var hasTransportationBookingsAsGuider = await _context.TransportationBookings.AnyAsync(tb => tb.GuiderId == id);
      var hasBookings = await _context.Bookings.AnyAsync(b => b.UserId == id);
      var hasHotelBookings = await _context.HotelBookings.AnyAsync(hb => hb.UserId == id);
      var hasTouristPointLikes = await _context.TouristPointLikes.AnyAsync(tl => tl.UserId == id);
      var hasPackages = await _context.Packages.AnyAsync(p => p.GuiderId == id);
      var hasHotels = await _context.Hotels.AnyAsync(h => h.VendorId == id);

      if (hasTransportationBookingsAsUser || hasTransportationBookingsAsGuider || hasBookings || hasHotelBookings || hasTouristPointLikes || hasPackages || hasHotels)
      {
        TempData["Error"] = "Cannot delete user because they are associated with bookings, transportation bookings, tourist point likes, packages, or hotels.";
        return RedirectToAction("Users");
      }

      if (!string.IsNullOrEmpty(user.ProfilePicture))
      {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/user/images");
        var filePath = Path.Combine(uploadsFolder, user.ProfilePicture);
        if (System.IO.File.Exists(filePath))
        {
          System.IO.File.Delete(filePath);
        }
      }

      await _userManager.DeleteAsync(user);
      TempData["Success"] = "User deleted successfully.";
      return RedirectToAction("Users");
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> PendingUsers()
    {
      var users = await _context.Users.Where(u => !u.IsApproved && u.PendingUserType != null).ToListAsync();
      return View(users);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveUser(string id)
    {
      var user = await _userManager.FindByIdAsync(id);
      if (user != null && user.PendingUserType != null)
      {
        user.IsApproved = true;
        user.UserType = user.PendingUserType;
        user.PendingUserType = null;
        await _userManager.AddToRoleAsync(user, user.UserType);
        await _userManager.UpdateAsync(user);
        try
        {
          if (!string.IsNullOrEmpty(user.Email))
          {
            await _emailService.SendApprovalConfirmationEmailAsync(user.Email, user.FirstName);
          }
        }
        catch (ArgumentNullException)
        {
          TempData["Error"] = "Failed to send approval email due to invalid email address.";
        }
        TempData["Success"] = "User approved successfully.";
      }
      return RedirectToAction("PendingUsers");
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectUser(string id)
    {
      var user = await _userManager.FindByIdAsync(id);
      if (user != null)
      {
        if (!string.IsNullOrEmpty(user.ProfilePicture))
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/user/images");
          var filePath = Path.Combine(uploadsFolder, user.ProfilePicture);
          if (System.IO.File.Exists(filePath))
          {
            System.IO.File.Delete(filePath);
          }
        }
        await _userManager.DeleteAsync(user);
        TempData["Success"] = "User rejected successfully.";
      }
      return RedirectToAction("PendingUsers");
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Countries()
    {
      var countries = await _context.Countries.ToListAsync();
      return View(countries);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult CreateCountry() => View();

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCountry(Country model)
    {
      if (ModelState.IsValid)
      {
        model.Id = Guid.NewGuid();
        _context.Countries.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Country created successfully.";
        return RedirectToAction("Countries");
      }
      return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditCountry(Guid id)
    {
      var country = await _context.Countries.FindAsync(id);
      if (country == null) return NotFound();
      return View(country);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCountry(Country model)
    {
      if (ModelState.IsValid)
      {
        _context.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Country updated successfully.";
        return RedirectToAction("Countries");
      }
      return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ViewCountry(Guid id)
    {
      var country = await _context.Countries.FindAsync(id);
      if (country == null) return NotFound();
      return View(country);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCountry(Guid id)
    {
      var country = await _context.Countries.FindAsync(id);
      if (country == null) return NotFound();
      if (await _context.Cities.AnyAsync(c => c.CountryId == id))
      {
        TempData["Error"] = "Cannot delete country with associated cities.";
        return RedirectToAction("Countries");
      }
      _context.Countries.Remove(country);
      await _context.SaveChangesAsync();
      TempData["Success"] = "Country deleted successfully.";
      return RedirectToAction("Countries");
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Cities()
    {
      var cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(cities);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateCity()
    {
      ViewBag.Countries = await _context.Countries.ToListAsync();
      return View();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCity(City model)
    {
      if (ModelState.IsValid)
      {
        _context.Cities.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "City created successfully.";
        return RedirectToAction("Cities");
      }
      ViewBag.Countries = await _context.Countries.ToListAsync();
      return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditCity(Guid id)
    {
      var city = await _context.Cities.FindAsync(id);
      if (city == null) return NotFound();
      ViewBag.Countries = await _context.Countries.ToListAsync();
      return View(city);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCity(City model)
    {
      if (ModelState.IsValid)
      {
        _context.Update(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "City updated successfully.";
        return RedirectToAction("Cities");
      }
      ViewBag.Countries = await _context.Countries.ToListAsync();
      return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ViewCity(Guid id)
    {
      var city = await _context.Cities.Include(c => c.Country).FirstOrDefaultAsync(c => c.Id == id);
      if (city == null) return NotFound();
      return View(city);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCity(Guid id)
    {
      var city = await _context.Cities.FindAsync(id);
      if (city == null) return NotFound();
      if (await _context.TouristPoints.AnyAsync(t => t.CityId == id))
      {
        TempData["Error"] = "Cannot delete city with associated tourist points.";
        return RedirectToAction("Cities");
      }
      _context.Cities.Remove(city);
      await _context.SaveChangesAsync();
      TempData["Success"] = "City deleted successfully.";
      return RedirectToAction("Cities");
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> TouristPoints()
    {
      var touristPoints = await _context.TouristPoints
          .Include(t => t.City)
          .ThenInclude(c => c!.Country)
          .ToListAsync();
      return View(touristPoints);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateTouristPoint()
    {
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTouristPoint(TouristPoint model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        string? imageFileName = null;
        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/touristpoints/images");
          Directory.CreateDirectory(uploadsFolder);
          imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
        }
        model.Image = imageFileName;
        _context.TouristPoints.Add(model);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Tourist Point created successfully.";
        return RedirectToAction("TouristPoints");
      }
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditTouristPoint(Guid id)
    {
      var touristPoint = await _context.TouristPoints.FindAsync(id);
      if (touristPoint == null) return NotFound();
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(touristPoint);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTouristPoint(TouristPoint model, IFormFile? Image)
    {
      if (ModelState.IsValid)
      {
        var existingTouristPoint = await _context.TouristPoints.FindAsync(model.Id);
        if (existingTouristPoint == null) return NotFound();

        string? imageFileName = existingTouristPoint.Image;
        if (Image != null)
        {
          var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/touristpoints/images");
          Directory.CreateDirectory(uploadsFolder);
          imageFileName = Guid.NewGuid().ToString() + Path.GetExtension(Image.FileName);
          var filePath = Path.Combine(uploadsFolder, imageFileName);
          using (var fileStream = new FileStream(filePath, FileMode.Create))
          {
            await Image.CopyToAsync(fileStream);
          }
          if (!string.IsNullOrEmpty(existingTouristPoint.Image))
          {
            var oldFilePath = Path.Combine(uploadsFolder, existingTouristPoint.Image);
            if (System.IO.File.Exists(oldFilePath))
            {
              System.IO.File.Delete(oldFilePath);
            }
          }
        }
        existingTouristPoint.Name = model.Name;
        existingTouristPoint.CityId = model.CityId;
        existingTouristPoint.Description = model.Description;
        existingTouristPoint.Image = imageFileName;

        _context.Update(existingTouristPoint);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Tourist Point updated successfully.";
        return RedirectToAction("TouristPoints");
      }
      ViewBag.Cities = await _context.Cities.Include(c => c.Country).ToListAsync();
      return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ViewTouristPoint(Guid id)
    {
      var touristPoint = await _context.TouristPoints
          .Include(t => t.City)
          .ThenInclude(c => c!.Country)
          .FirstOrDefaultAsync(t => t.Id == id);
      if (touristPoint == null) return NotFound();
      return View(touristPoint);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTouristPoint(Guid id)
    {
      var touristPoint = await _context.TouristPoints.FindAsync(id);
      if (touristPoint == null) return NotFound();

      if (!string.IsNullOrEmpty(touristPoint.Image))
      {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/touristpoints/images");
        var filePath = Path.Combine(uploadsFolder, touristPoint.Image);
        if (System.IO.File.Exists(filePath))
        {
          System.IO.File.Delete(filePath);
        }
      }

      _context.TouristPoints.Remove(touristPoint);
      await _context.SaveChangesAsync();
      TempData["Success"] = "Tourist Point deleted successfully.";
      return RedirectToAction("TouristPoints");
    }
  }
}
