using KarnelTravelGuide.Areas.Identity.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace KarnelTravelGuide.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<KarnelTravelGuideUser> _signInManager;
        private readonly UserManager<KarnelTravelGuideUser> _userManager;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(SignInManager<KarnelTravelGuideUser> signInManager, UserManager<KarnelTravelGuideUser> userManager, ILogger<LoginModel> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = null!;

        public string? ApprovalMessage { get; set; }

        public string? ReturnUrl { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; } = null!;

            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; } = null!;

            [Display(Name = "Remember me?")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");
            ReturnUrl = returnUrl;

            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            var user = await _userManager.GetUserAsync(User);
            if (user != null && !user.IsApproved && !string.IsNullOrEmpty(user.PendingUserType))
            {
                ApprovalMessage = $"Your {user.PendingUserType} account is pending approval. Please wait for admin approval.";
            }
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ReturnUrl = returnUrl;

            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(Input.Email);
                if (user != null && !user.IsApproved && !string.IsNullOrEmpty(user.PendingUserType))
                {
                    ApprovalMessage = $"Your {user.PendingUserType} account is pending approval. Please wait for admin approval.";
                    return Page();
                }

                var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);
                if (result.Succeeded)
                {
                  _logger.LogInformation("User logged in.");
                  if (await _userManager.IsInRoleAsync(user!, "Admin"))
                    return RedirectToAction("Dashboard", "Admin");
                  if (await _userManager.IsInRoleAsync(user!, "Vendor"))
                    return RedirectToAction("Dashboard", "Vendor");
                  if (await _userManager.IsInRoleAsync(user!, "Guider"))
                    return RedirectToAction("Dashboard", "Guider");
                  return RedirectToAction("Dashboard", "User");
                }
                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User account locked out.");
                    return RedirectToPage("./Lockout");
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Invalid login attempt.");
                    return Page();
                }
            }
            return Page();
        }
    }
}
