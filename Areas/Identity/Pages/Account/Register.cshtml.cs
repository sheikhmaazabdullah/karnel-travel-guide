using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace KarnelTravelGuide.Areas.Identity.Pages.Account
{
  public class RegisterModel : PageModel
  {
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
      [Required]
      [Display(Name = "Role Choice")]
      public string RoleChoice { get; set; } = null!;
    }

    public IActionResult OnGet()
    {
      return Page();
    }

    public IActionResult OnPost()
    {
      if (ModelState.IsValid)
      {
        if (Input.RoleChoice == "Customer")
        {
          return RedirectToPage("/Account/RegisterCustomer");
        }
        return RedirectToPage("/Account/RoleSelection", new { role = Input.RoleChoice });
      }
      return Page();
    }
  }
}
