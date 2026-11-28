using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IskolarTunes.Areas.Identity.Pages.Account.Manage;

// Username and phone now live in Settings.
public class IndexModel : PageModel
{
    public IActionResult OnGet() => RedirectToAction("Index", "Settings", new { area = "" }, "account");

    public IActionResult OnPost() => RedirectToAction("Index", "Settings", new { area = "" }, "account");
}