using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using System;
using System.IO;
using System.Threading.Tasks;
using KarnelTravelGuide.Areas.Identity.Data;
using System.ComponentModel.DataAnnotations;

namespace KarnelTravelGuide.Controllers
{
  [Authorize]
  public class AccountController : Controller
  {
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly SignInManager<KarnelTravelGuideUser> _signInManager;
    private readonly IWebHostEnvironment _environment;

    public AccountController(
        UserManager<KarnelTravelGuideUser> userManager,
        SignInManager<KarnelTravelGuideUser> signInManager,
        IWebHostEnvironment environment)
    {
      _userManager = userManager;
      _signInManager = signInManager;
      _environment = environment;
    }

    public class InputModel
    {
      public string Id { get; set; } = string.Empty;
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
      [Required(ErrorMessage = "Gender is required.")]
      [Display(Name = "Gender")]
      public string Gender { get; set; } = string.Empty;
      [Display(Name = "Business Name")]
      public string? BusinessName { get; set; }
      [Display(Name = "Business Type")]
      public string? BusinessType { get; set; }
      [Display(Name = "Website")]
      public string? Website { get; set; }
      [Display(Name = "Bank Details")]
      public string? BankDetails { get; set; }
      [Display(Name = "Profile Picture")]
      public IFormFile? ProfilePicture { get; set; }
      [Display(Name = "Current Profile Picture")]
      public string? CurrentProfilePicture { get; set; }
      [DataType(DataType.Password)]
      [Display(Name = "Current Password")]
      public string? CurrentPassword { get; set; }
      [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
      [DataType(DataType.Password)]
      [Display(Name = "New Password")]
      public string? NewPassword { get; set; }
      [DataType(DataType.Password)]
      [Display(Name = "Confirm new password")]
      [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
      public string? ConfirmNewPassword { get; set; }
    }

    public async Task<IActionResult> EditUser(string id)
    {
      var currentUser = await _userManager.GetUserAsync(User);
      if (currentUser == null || currentUser.Id != id)
      {
        return Forbid(); // Prevent users from editing other users' profiles
      }

      var user = await _userManager.FindByIdAsync(id);
      if (user == null)
      {
        return NotFound();
      }

      var model = new InputModel
      {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        FirstName = user.FirstName ?? string.Empty,
        LastName = user.LastName ?? string.Empty,
        Gender = user.Gender ?? string.Empty,
        BusinessName = user.BusinessName,
        BusinessType = user.BusinessType,
        Website = user.Website,
        BankDetails = user.BankDetails,
        CurrentProfilePicture = user.ProfilePicture
      };

      ViewBag.IsVendor = await _userManager.IsInRoleAsync(user, "Vendor");
      ViewBag.IsCustomer = await _userManager.IsInRoleAsync(user, "Customer");

      return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditUser(InputModel model)
    {
      var currentUser = await _userManager.GetUserAsync(User);
      if (currentUser == null || currentUser.Id != model.Id)
      {
        return Forbid();
      }

      if (!ModelState.IsValid)
      {
        ViewBag.IsVendor = await _userManager.IsInRoleAsync(currentUser, "Vendor");
        ViewBag.IsCustomer = await _userManager.IsInRoleAsync(currentUser, "Customer");
        return View(model);
      }

      if (string.IsNullOrEmpty(model.Email) || string.IsNullOrEmpty(model.FirstName) ||
          string.IsNullOrEmpty(model.LastName) || string.IsNullOrEmpty(model.Gender))
      {
        ModelState.AddModelError("Input", "Email, First Name, Last Name, and Gender cannot be empty.");
        ViewBag.IsVendor = await _userManager.IsInRoleAsync(currentUser, "Vendor");
        ViewBag.IsCustomer = await _userManager.IsInRoleAsync(currentUser, "Customer");
        return View(model);
      }

      var user = await _userManager.FindByIdAsync(model.Id);
      if (user == null)
      {
        return NotFound();
      }

      bool isVendor = await _userManager.IsInRoleAsync(user, "Vendor");
      bool isCustomer = await _userManager.IsInRoleAsync(user, "Customer");

      user.Email = model.Email;
      user.UserName = model.Email;
      user.FirstName = model.FirstName;
      user.LastName = model.LastName;
      user.Gender = model.Gender;
      if (isVendor)
      {
        user.BusinessName = model.BusinessName;
        user.BusinessType = model.BusinessType;
        user.Website = model.Website;
      }
      else
      {
        user.BusinessName = null;
        user.BusinessType = null;
        user.Website = null;
      }
      if (isCustomer)
      {
        user.BankDetails = model.BankDetails;
      }
      else
      {
        user.BankDetails = null;
      }

      if (model.ProfilePicture != null)
      {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/user/images");
        Directory.CreateDirectory(uploadsFolder);
        var profilePictureFileName = Guid.NewGuid().ToString() + Path.GetExtension(model.ProfilePicture.FileName);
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
        user.ProfilePicture = profilePictureFileName;
      }

      var result = await _userManager.UpdateAsync(user);
      if (result.Succeeded)
      {
        if (!string.IsNullOrEmpty(model.NewPassword))
        {
          if (string.IsNullOrEmpty(model.CurrentPassword))
          {
            ModelState.AddModelError("CurrentPassword", "Current password is required to change the password.");
            ViewBag.IsVendor = isVendor;
            ViewBag.IsCustomer = isCustomer;
            return View(model);
          }

          var checkPassword = await _userManager.CheckPasswordAsync(user, model.CurrentPassword);
          if (!checkPassword)
          {
            ModelState.AddModelError("CurrentPassword", "Current password is incorrect.");
            ViewBag.IsVendor = isVendor;
            ViewBag.IsCustomer = isCustomer;
            return View(model);
          }

          var token = await _userManager.GeneratePasswordResetTokenAsync(user);
          var passwordResult = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
          if (!passwordResult.Succeeded)
          {
            foreach (var error in passwordResult.Errors)
            {
              ModelState.AddModelError(string.Empty, error.Description);
            }
            ViewBag.IsVendor = isVendor;
            ViewBag.IsCustomer = isCustomer;
            return View(model);
          }
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Account updated successfully.";
        return RedirectToAction("EditUser", new { id = user.Id });
      }

      foreach (var error in result.Errors)
      {
        ModelState.AddModelError(string.Empty, error.Description);
      }
      ViewBag.IsVendor = isVendor;
      ViewBag.IsCustomer = isCustomer;
      return View(model);
    }
  }
}
