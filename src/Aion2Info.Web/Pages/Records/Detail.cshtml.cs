using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Aion2Info.Web.Pages.Records;

public class DetailModel(RecordDetailService recordService) : PageModel
{
    public RecordDetailDto? Record { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        Record = await recordService.GetRecordDetailAsync(id);

        if (Record is null) return NotFound();

        return Page();
    }
}
