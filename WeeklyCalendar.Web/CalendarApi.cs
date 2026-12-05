using System.Globalization;
using MediatR;
using WeeklyCalendar.Application;

namespace WeeklyCalendar.Web;

internal static class CalendarApi
{
    public static void MapCalendarApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");
        api.MapGet("/categories", async (ISender sender, CancellationToken ct) =>
            await sender.Send(new GetCategoriesQuery(), ct));

        var plans = api.MapGroup("/plans");
        plans.MapGet("", List);
        plans.MapGet("/{id:guid}", Get);
        plans.MapGet("/{id:guid}/revisions", GetRevisions);
        plans.MapPost("", Create);
        plans.MapPut("/{id:guid}", (Guid id, PlanBody body, HttpRequest request, ISender sender, CancellationToken ct) =>
            Write(() => Update(id, body, request, sender, ct)));
        plans.MapDelete("/{id:guid}", (Guid id, HttpRequest request, ISender sender, CancellationToken ct) =>
            Write(async () =>
            {
                await sender.Send(new DeletePlanCommand(id, ReadVersion(request)), ct);
                return Results.NoContent();
            }));
    }

    private static async Task<IResult> List(string? weekStart, bool? includeDeleted, ISender sender, CancellationToken ct)
    {
        if (!DateOnly.TryParseExact(weekStart, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || date < new DateOnly(1, 1, 8) || date > new DateOnly(9999, 12, 26))
            return Results.Problem("ระบุ weekStart เป็นวันที่ในรูปแบบ YYYY-MM-DD", statusCode: 400);

        var entries = await sender.Send(new ListPlansQuery(date, includeDeleted == true), ct);
        return Results.Ok(entries.Select(plan => plan with
        {
            StartsAt = AsUtc(plan.StartsAt),
            EndsAt = AsUtc(plan.EndsAt),
            DeletedAt = plan.DeletedAt is { } deletedAt ? AsUtc(deletedAt) : null
        }).ToArray());
    }

    private static async Task<IResult> Get(Guid id, HttpResponse response, ISender sender, CancellationToken ct)
    {
        var plan = await sender.Send(new GetEditPlanQuery(id), ct);
        if (plan is null)
            return Results.NotFound();

        response.Headers.ETag = $"\"{Convert.ToBase64String(plan.RowVersion)}\"";
        return Results.Ok(new CalendarPlan(plan.Id, plan.Title, plan.CategoryId, AsUtc(plan.StartsAt),
            AsUtc(plan.EndsAt), plan.Notes, plan.RowVersion, null));
    }

    private static async Task<IResult> GetRevisions(Guid id, ISender sender, CancellationToken ct)
    {
        var history = await sender.Send(new GetHistoryQuery(id), ct);
        return history is null ? Results.NotFound() : Results.Ok(history.Entries);
    }

    private static Task<IResult> Create(PlanBody body, ISender sender, CancellationToken ct) => Write(async () =>
    {
        var id = await sender.Send(new CreatePlanCommand(body.ToDraft()), ct);
        return Results.Created($"/api/plans/{id}", new { id });
    });

    private static async Task<IResult> Update(Guid id, PlanBody body, HttpRequest request, ISender sender, CancellationToken ct)
    {
        await sender.Send(new UpdatePlanCommand(id, ReadVersion(request), body.ToDraft()), ct);
        return Results.NoContent();
    }

    private static byte[] ReadVersion(HttpRequest request)
    {
        var value = request.Headers.IfMatch.ToString().Trim();
        if (value.Length == 0)
            throw new MissingVersionException();

        if (value.Length == 14 && value[0] == '"' && value[^1] == '"')
        {
            var version = new byte[8];
            if (Convert.TryFromBase64Chars(value.AsSpan(1, value.Length - 2), version, out var size)
                && size == version.Length)
                return version;
        }

        throw new PlanInputException("ระบุ If-Match เป็น ETag ของแผน");
    }

    private static async Task<IResult> Write(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (MissingVersionException)
        {
            return Results.Problem("ต้องระบุ If-Match", statusCode: 428);
        }
        catch (PlanInputException ex)
        {
            return Results.Problem(ex.Message, statusCode: 400);
        }
        catch (PlanConflictException ex)
        {
            return Results.Problem(ex.Message, statusCode: 412);
        }
    }

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private sealed class MissingVersionException : Exception { }

    internal sealed record PlanBody(string? Title, Guid CategoryId, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt,
        string? Notes)
    {
        public PlanDraft ToDraft()
        {
            if (StartsAt is null || EndsAt is null)
                throw new PlanInputException("ระบุเวลาเริ่มและเวลาจบ");
            return new(Title, CategoryId, StartsAt.Value.UtcDateTime, EndsAt.Value.UtcDateTime, Notes);
        }
    }
}
