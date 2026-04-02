using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Aion2Info.Web.Pages.Dungeons;

public class IndexModel(DungeonService svc) : PageModel
{
    public IReadOnlyList<DungeonSummaryDto> Dungeons { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Dungeons = await svc.GetDungeonListAsync();
    }
}
