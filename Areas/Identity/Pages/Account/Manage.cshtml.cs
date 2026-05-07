using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using KarnelTravelGuide.Areas.Identity.Data;
using System.ComponentModel.DataAnnotations;

namespace KarnelTravelGuide.Areas.Identity.Pages.Account
{
  public class ManageModel : PageModel
  {
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly SignInManager<KarnelTravelGuideUser> _signInManager;
    private readonly IWebHostEnvironment _environment;

    public ManageModel(
        UserManager<KarnelTravelGuideUser> userManager,
        SignInManager<KarnelTravelGuideUser> signInManager,
        IWebHostEnvironment environment)
    {
      _userManager = userManager;
      _signInManager = signInManager;
      _environment = environment;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool IsVendor { get; set; }
    public bool IsCustomer { get; set; }

    public class InputModel
    {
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
      public string Gender { get; set; } = string.Empty; // Changed to non-nullable with default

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

    public async Task<IActionResult> OnGetAsync()
    {
      var user = await _userManager.GetUserAsync(User);
      if (user == null)
      {
        return NotFound();
      }

      IsVendor = await _userManager.IsInRoleAsync(user, "Vendor");
      IsCustomer = await _userManager.IsInRoleAsync(user, "Customer");

      Input = new InputModel
      {
        Email = user.Email ?? string.Empty,
        FirstName = user.FirstName ?? string.Empty,
        LastName = user.LastName ?? string.Empty,
        Gender = user.Gender ?? string.Empty, // Ensure non-null
        BusinessName = user.BusinessName,
        BusinessType = user.BusinessType,
        Website = user.Website,
        BankDetails = user.BankDetails,
        CurrentProfilePicture = user.ProfilePicture
      };

      return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
      if (!ModelState.IsValid)
      {
        return Page();
      }

      if (string.IsNullOrEmpty(Input.Email) || string.IsNullOrEmpty(Input.FirstName) || string.IsNullOrEmpty(Input.LastName) || string.IsNullOrEmpty(Input.Gender))
      {
        ModelState.AddModelError("Input", "Email, First Name, Last Name, and Gender cannot be empty.");
        return Page();
      }

      var user = await _userManager.GetUserAsync(User);
      if (user == null)
      {
        return NotFound();
      }

      IsVendor = await _userManager.IsInRoleAsync(user, "Vendor");
      IsCustomer = await _userManager.IsInRoleAsync(user, "Customer");

      user.Email = Input.Email;
      user.UserName = Input.Email;
      user.FirstName = Input.FirstName;
      user.LastName = Input.LastName;
      user.Gender = Input.Gender; // Safe assignment since Input.Gender is non-nullable
      if (IsVendor)
      {
        user.BusinessName = Input.BusinessName;
        user.BusinessType = Input.BusinessType;
        user.Website = Input.Website;
      }
      else
      {
        user.BusinessName = null;
        user.BusinessType = null;
        user.Website = null;
      }
      if (IsCustomer)
      {
        user.BankDetails = Input.BankDetails;
      }
      else
      {
        user.BankDetails = null;
      }

      if (Input.ProfilePicture != null)
      {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/user/images");
        Directory.CreateDirectory(uploadsFolder);
        var profilePictureFileName = Guid.NewGuid().ToString() + Path.GetExtension(Input.ProfilePicture.FileName);
        var filePath = Path.Combine(uploadsFolder, profilePictureFileName);
        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
          await Input.ProfilePicture.CopyToAsync(fileStream);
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
        if (!string.IsNullOrEmpty(Input.NewPassword))
        {
          if (string.IsNullOrEmpty(Input.CurrentPassword))
          {
            ModelState.AddModelError("Input.CurrentPassword", "Current password is required to change the password.");
            return Page();
          }

          var checkPassword = await _userManager.CheckPasswordAsync(user, Input.CurrentPassword);
          if (!checkPassword)
          {
            ModelState.AddModelError("Input.CurrentPassword", "Current password is incorrect.");
            return Page();
          }

          var token = await _userManager.GeneratePasswordResetTokenAsync(user);
          var passwordResult = await _userManager.ResetPasswordAsync(user, token, Input.NewPassword);
          if (!passwordResult.Succeeded)
          {
            foreach (var error in passwordResult.Errors)
            {
              ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
          }
        }

        await _signInManager.RefreshSignInAsync(user);
        TempData["Success"] = "Account updated successfully.";
        return RedirectToPage();
      }

      foreach (var error in result.Errors)
      {
        ModelState.AddModelError(string.Empty, error.Description);
      }
      return Page();
    }
  }
}
