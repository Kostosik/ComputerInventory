using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Inventory.Web.Pages;

public sealed class IndexModel : PageModel
{
    public IActionResult OnGet()
    {
        return RedirectToPage("/Computers/Index");
    }
}