using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WeeklyCalendar.Application;
using WeeklyCalendar.Domain;

namespace WeeklyCalendar.Infrastructure;

internal sealed class CalendarStore(CalendarDbContext db) : IPlanReader, IPlanWriter
{
    private static readonly JsonSerializerOptions SnapshotJson = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<CalendarPlan>> ListAsync(DateTime startUtc, DateTime endUtc, bool includeDeleted,
        CancellationToken cancellationToken) =>
        await db.Plans.AsNoTracking()
            .Where(x => (includeDeleted || x.DeletedAt == null) && x.StartsAt < endUtc && x.EndsAt > startUtc)
            .OrderBy(x => x.StartsAt).ThenBy(x => x.EndsAt).ThenBy(x => x.Id)
            .Select(x => new CalendarPlan(x.Id, x.Title, x.CategoryId, x.StartsAt, x.EndsAt, x.Notes,
                x.RowVersion, x.DeletedAt))
            .ToListAsync(cancellationToken);


    public Task<EditablePlan?> GetEditAsync(Guid id, CancellationToken cancellationToken) =>
        db.Plans.AsNoTracking().Where(x => x.Id == id && x.DeletedAt == null)
            .Select(x => new EditablePlan(x.Id, x.Title, x.CategoryId, x.StartsAt, x.EndsAt, x.Notes, x.RowVersion))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<PlanHistory?> GetHistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        var plan = await db.Plans.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (plan is null)
            return null;

        var revisions = await db.Revisions.AsNoTracking().Where(x => x.PlanId == id)
            .OrderByDescending(x => x.Number).ToListAsync(cancellationToken);
        var entries = revisions.Select(x => new RevisionEntry(x.Number, x.Action,
            JsonSerializer.Deserialize<PlanSnapshot>(x.Snapshot, SnapshotJson)!,
            DateTime.SpecifyKind(x.RecordedAt, DateTimeKind.Utc))).ToList();
        var latest = entries.FirstOrDefault()?.Snapshot;
        return new(id, latest?.Title ?? plan.Title, (latest is null ? plan.DeletedAt : latest.DeletedAt).HasValue, entries);
    }


    public async Task<IReadOnlyList<CategoryOption>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        await db.Categories.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new CategoryOption(x.Id, x.Name, x.Color, x.ArchivedAt.HasValue)).ToListAsync(cancellationToken);

    public Task<Plan?> FindActiveAsync(Guid id, CancellationToken cancellationToken) =>
        db.Plans.SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, cancellationToken);

    public Task<Category?> FindCategoryAsync(Guid id, CancellationToken cancellationToken) =>
        db.Categories.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task SaveAsync(Plan plan, PlanChange change, byte[]? expectedVersion, CancellationToken cancellationToken)
    {
        var number = 1;
        if (expectedVersion is null)
        {
            db.Plans.Add(plan);
        }
        else
        {
            var entry = db.Entry(plan);
            entry.Property(x => x.RowVersion).OriginalValue = expectedVersion;
            entry.Property(x => x.UpdatedAt).IsModified = true;
            number += await db.Revisions.Where(x => x.PlanId == plan.Id)
                .MaxAsync(x => (int?)x.Number, cancellationToken) ?? 0;
        }

        db.Revisions.Add(new PlanRevision
        {
            Id = Guid.CreateVersion7(),
            PlanId = plan.Id,
            Number = number,
            Action = change.Action,
            Snapshot = JsonSerializer.Serialize(change.Snapshot, SnapshotJson),
            RecordedAt = change.RecordedAt
        });

        // EF Core includes the plan and revision in the same SaveChanges transaction.
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PlanConflictException();
        }
        catch (DbUpdateException ex) when (expectedVersion is not null && ex.InnerException is SqlException sql &&
            sql.Number is 2601 or 2627 && sql.Message.Contains("UX_plan_revisions_number", StringComparison.Ordinal))
        {
            throw new PlanConflictException();
        }
        catch (DbUpdateException ex)
        {
            throw new PlanWriteException(ex);
        }
    }
}
