using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace KarnelTravelGuide.Areas.Identity.Pages.Account
{
  public class RegisterConfirmationModel : PageModel
  {
    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public void OnGet()
    {
      ReturnUrl = ReturnUrl ?? Url.Content("~/");
    }
  }
}
