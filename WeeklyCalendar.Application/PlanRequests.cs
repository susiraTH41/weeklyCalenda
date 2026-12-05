using MediatR;
using WeeklyCalendar.Domain;

namespace WeeklyCalendar.Application;

public sealed record CreatePlanCommand(PlanDraft Draft) : IRequest<Guid>;
public sealed record UpdatePlanCommand(Guid Id, byte[] RowVersion, PlanDraft Draft) : IRequest;
public sealed record DeletePlanCommand(Guid Id, byte[] RowVersion) : IRequest;
public sealed record ListPlansQuery(DateOnly Date, bool IncludeDeleted) : IRequest<IReadOnlyList<CalendarPlan>>;
public sealed record GetEditPlanQuery(Guid Id) : IRequest<EditablePlan?>;
public sealed record GetHistoryQuery(Guid Id) : IRequest<PlanHistory?>;
public sealed record GetCategoriesQuery : IRequest<IReadOnlyList<CategoryOption>>;

public sealed record PlanDraft(string? Title, Guid CategoryId, DateTime StartsAt, DateTime EndsAt, string? Notes);

public sealed record CategoryOption(Guid Id, string Name, string Color, bool Archived);
public sealed record EditablePlan(Guid Id, string Title, Guid CategoryId, DateTime StartsAt, DateTime EndsAt, string? Notes, byte[] RowVersion);
public sealed record CalendarPlan(Guid Id, string Title, Guid CategoryId, DateTime StartsAt, DateTime EndsAt,
    string? Notes, byte[] RowVersion, DateTime? DeletedAt);
public sealed record PlanHistory(Guid Id, string Title, bool Deleted, IReadOnlyList<RevisionEntry> Entries);
public sealed record RevisionEntry(int Number, string Action, PlanSnapshot Snapshot, DateTime RecordedAt);

public interface IPlanReader
{
    Task<IReadOnlyList<CalendarPlan>> ListAsync(DateTime startUtc, DateTime endUtc, bool includeDeleted,
        CancellationToken cancellationToken);
    Task<EditablePlan?> GetEditAsync(Guid id, CancellationToken cancellationToken);
    Task<PlanHistory?> GetHistoryAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<CategoryOption>> GetCategoriesAsync(CancellationToken cancellationToken);
}

public interface IPlanWriter
{
    Task<Plan?> FindActiveAsync(Guid id, CancellationToken cancellationToken);
    Task<Category?> FindCategoryAsync(Guid id, CancellationToken cancellationToken);
    Task SaveAsync(Plan plan, PlanChange change, byte[]? expectedVersion, CancellationToken cancellationToken);
}

public sealed record PlanChange(string Action, PlanSnapshot Snapshot, DateTime RecordedAt);
public sealed record PlanSnapshot(Guid Id, string Title, Guid CategoryId, string CategoryName, string CategoryColor,
    DateTime StartsAt, DateTime EndsAt, string? Notes, DateTime CreatedAt, DateTime UpdatedAt, DateTime? DeletedAt)
{
    public static PlanSnapshot From(Plan plan, Category category) =>
        new(plan.Id, plan.Title, category.Id, category.Name, category.Color, plan.StartsAt, plan.EndsAt,
            plan.Notes, plan.CreatedAt, plan.UpdatedAt, plan.DeletedAt);
}

public sealed class PlanConflictException() : Exception("แผนนี้มีการเปลี่ยนแปลงหลังเปิดฟอร์ม กรุณาเปิดข้อมูลล่าสุดก่อนทำรายการอีกครั้ง");
public sealed class PlanInputException(string message) : Exception(message);
public sealed class PlanWriteException(Exception innerException) : Exception("บันทึกการเปลี่ยนแปลงไม่สำเร็จ กรุณาลองอีกครั้ง", innerException);
