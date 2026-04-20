using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Aion2Info.Web.Pages.Characters;

public class DetailModel(CharacterProfileService svc) : PageModel
{
    public CharacterProfileDto? Profile { get; private set; }

    public async Task<IActionResult> OnGetAsync(string name, int serverId)
    {
        Profile = await svc.GetProfileAsync(name, serverId);

        if (Profile is null) return NotFound();

        return Page();
    }
}
