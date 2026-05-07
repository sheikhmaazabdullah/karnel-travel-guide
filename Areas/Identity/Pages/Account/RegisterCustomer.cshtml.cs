using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using KarnelTravelGuide.Areas.Identity.Data;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using System.IO;

namespace KarnelTravelGuide.Areas.Identity.Pages.Account
{
  public class RegisterCustomerModel : PageModel
  {
    private readonly UserManager<KarnelTravelGuideUser> _userManager;
    private readonly SignInManager<KarnelTravelGuideUser> _signInManager;
    private readonly IWebHostEnvironment _environment;

    public RegisterCustomerModel(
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

      [Display(Name = "Gender")]
      public string? Gender { get; set; }

      [Required(ErrorMessage = "Password is required.")]
      [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
      [DataType(DataType.Password)]
      [Display(Name = "Password")]
      public string Password { get; set; } = string.Empty;

      [DataType(DataType.Password)]
      [Display(Name = "Confirm password")]
      [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
      public string ConfirmPassword { get; set; } = string.Empty;

      [Display(Name = "Bank Details")]
      public string? BankDetails { get; set; }

      [Display(Name = "Profile Picture")]
      public IFormFile? ProfilePicture { get; set; }
    }

    public IActionResult OnGet()
    {
      return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
      if (!ModelState.IsValid)
      {
        return Page();
      }

      if (string.IsNullOrEmpty(Input.Email))
      {
        ModelState.AddModelError("Input.Email", "Email cannot be empty.");
        return Page();
      }

      string? profilePictureFileName = null;
      if (Input.ProfilePicture != null)
      {
        var uploadsFolder = Path.Combine(_environment.WebRootPath, "storage/user/images");
        Directory.CreateDirectory(uploadsFolder);
        profilePictureFileName = Guid.NewGuid().ToString() + Path.GetExtension(Input.ProfilePicture.FileName);
        var filePath = Path.Combine(uploadsFolder, profilePictureFileName);
        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
          await Input.ProfilePicture.CopyToAsync(fileStream);
        }
      }

      var user = new KarnelTravelGuideUser
      {
        UserName = Input.Email,
        Email = Input.Email,
        FirstName = Input.FirstName,
        LastName = Input.LastName,
        Gender = Input.Gender ?? string.Empty,
        UserType = "Customer",
        IsApproved = true,
        BankDetails = Input.BankDetails,
        ProfilePicture = profilePictureFileName,
        EmailConfirmed = true
      };

      var result = await _userManager.CreateAsync(user, Input.Password);
      if (result.Succeeded)
      {
        await _userManager.AddToRoleAsync(user, "Customer");
        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToPage("/Index");
      }

      foreach (var error in result.Errors)
      {
        ModelState.AddModelError(string.Empty, error.Description);
      }
      return Page();
    }
  }
}
