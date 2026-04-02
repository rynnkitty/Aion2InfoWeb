using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Aion2Info.Web.Pages.Dungeons;

public class DetailModel(DungeonService svc) : PageModel
{
    public DungeonStatsDto? Stats { get; private set; }

    public async Task<IActionResult> OnGetAsync(int dungeonId)
    {
        Stats = await svc.GetDungeonStatsAsync(dungeonId);

        if (Stats is null) return NotFound();

        return Page();
    }
}
