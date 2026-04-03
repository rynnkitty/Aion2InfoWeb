using System.ComponentModel.DataAnnotations;
using Aion2Info.Web.Dtos;
using Aion2Info.Web.Services;

namespace Aion2Info.Web.Endpoints;

/// <summary>전투 기록 관련 Minimal API 엔드포인트</summary>
public static class RecordsEndpoints
{
    public static void MapRecordsEndpoints(this WebApplication app)
    {
        app.MapPost("/api/records", async (CombatRecordUploadDto dto, CombatMergeService mergeService) =>
        {
            // Minimal API는 자동 ModelState 검증이 없으므로 수동 검증
            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(dto);
            if (!Validator.TryValidateObject(dto, validationContext, validationResults, validateAllProperties: true))
            {
                var errorMessage = string.Join("; ", validationResults.Select(r => r.ErrorMessage));
                return Results.BadRequest(new ErrorResponseDto { Error = errorMessage });
            }

            var (sessionId, merged, isDuplicate) = await mergeService.ProcessUploadAsync(dto);

            if (isDuplicate)
                return Results.Conflict(new ErrorResponseDto { Error = "같은 업로더가 이미 이 전투를 업로드했습니다." });

            return Results.Ok(new CombatRecordResponseDto { SessionId = sessionId, Merged = merged });
        }).RequireCors("AllowAion2Client");

        app.MapGet("/api/records/{sessionId:int}", async (int sessionId, RecordDetailService svc) =>
        {
            var detail = await svc.GetRecordDetailAsync(sessionId);
            return detail is null ? Results.NotFound() : Results.Ok(detail);
        }).WithName("GetRecordDetail");

        app.MapGet("/api/records/{sessionId:int}/timeline", async (int sessionId, TimelineService svc) =>
        {
            var timeline = await svc.GetTimelineAsync(sessionId);
            return timeline is null ? Results.NotFound() : Results.Ok(timeline);
        }).WithName("GetRecordTimeline");
    }
}
