using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

namespace KarnelTravelGuide.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<KarnelTravelGuideUser> _userManager;
        private readonly EmailService _emailService;
        private readonly ILogger<ForgotPasswordModel> _logger;

        public ForgotPasswordModel(UserManager<KarnelTravelGuideUser> userManager, EmailService emailService, ILogger<ForgotPasswordModel> logger)
        {
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
            Input = new InputModel();
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public class InputModel
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(Input.Email);
                if (user == null || !(await _userManager.IsEmailConfirmedAsync(user)))
                {
                    _logger.LogInformation("Password reset requested for non-existent or unconfirmed email: {Email}", Input.Email);
                    return RedirectToPage("./ForgotPasswordConfirmation");
                }

                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                var callbackUrl = Url.Page(
                    "/Account/ResetPassword",
                    pageHandler: null,
                    values: new { area = "Identity", code, email = Input.Email },
                    protocol: Request.Scheme);

                if (string.IsNullOrEmpty(callbackUrl))
                {
                    _logger.LogError("Failed to generate password reset URL for {Email}", Input.Email);
                    return BadRequest("Failed to generate password reset URL.");
                }

                var htmlMessage = $@"
                    <html>
                        <body style='font-family: Arial, sans-serif; color: #333; line-height: 1.6;'>
                            <table width='100%' cellpadding='0' cellspacing='0' style='max-width: 600px; margin: 0 auto; border: 1px solid #e0e0e0;'>
                                <tr>
                                    <td style='background-color: #7AB730; padding: 20px; text-align: center;'>
                                        <h1 style='color: #ffffff; margin: 0;'>Karnel Travel Guide</h1>
                                    </td>
                                </tr>
                                <tr>
                                    <td style='padding: 20px;'>
                                        <h2 style='color: #7AB730;'>Password Reset Request</h2>
                                        <p>Dear {HtmlEncoder.Default.Encode(user.FirstName ?? "User")},</p>
                                        <p>We received a request to reset your password for your Karnel Travel Guide account. Please click the button below to set a new password:</p>
                                        <p style='text-align: center;'>
                                            <a href='{HtmlEncoder.Default.Encode(callbackUrl)}' style='display: inline-block; padding: 10px 20px; background-color: #7AB730; color: #ffffff; text-decoration: none; border-radius: 5px;'>Reset Password</a>
                                        </p>
                                        <p>This link will expire in 2 hours for security reasons.</p>
                                        <p>If you did not request a password reset, please ignore this email or contact our support team at <a href='mailto:karneltravelguides@gmail.com'>karneltravelguides@gmail.com</a>.</p>
                                        <p>Thank you,<br>The Karnel Travel Guide Team</p>
                                    </td>
                                </tr>
                                <tr>
                                    <td style='background-color: #f8f8f8; padding: 10px; text-align: center; font-size: 12px;'>
                                        <p>&copy; {DateTime.Now.Year} Karnel Travel Guide. All rights reserved.</p>
                                        <p><a href='https://localhost:7249'>Visit our website</a> | <a href='mailto:karneltravelguides@gmail.com'>Contact Support</a></p>
                                    </td>
                                </tr>
                            </table>
                        </body>
                    </html>";

                try
                {
                    await _emailService.SendEmailAsync(Input.Email, "Reset Your Password - Karnel Travel Guide", htmlMessage);
                    _logger.LogInformation("Password reset email sent to {Email}", Input.Email);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send password reset email to {Email}", Input.Email);
                    ModelState.AddModelError(string.Empty, "Failed to send reset email. Please try again later.");
                    return Page();
                }

                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            return Page();
        }
    }
}
