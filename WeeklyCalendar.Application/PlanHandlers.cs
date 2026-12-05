using MediatR;
using WeeklyCalendar.Domain;

namespace WeeklyCalendar.Application;

public sealed class PlanCommandHandler(IPlanWriter writer, TimeProvider clock) :
    IRequestHandler<CreatePlanCommand, Guid>, IRequestHandler<UpdatePlanCommand>, IRequestHandler<DeletePlanCommand>
{
    public async Task<Guid> Handle(CreatePlanCommand request, CancellationToken cancellationToken)
    {
        var details = Validate(request.Draft);
        var category = await GetCategoryAsync(details.CategoryId, null, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var plan = Plan.Create(details, now);
        await writer.SaveAsync(plan, new("created", PlanSnapshot.From(plan, category), now), null, cancellationToken);
        return plan.Id;
    }

    public async Task Handle(UpdatePlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await GetCurrentAsync(request.Id, request.RowVersion, cancellationToken);
        var details = Validate(request.Draft);
        var category = await GetCategoryAsync(details.CategoryId, plan.CategoryId, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        plan.Update(details, now);
        await writer.SaveAsync(plan, new("updated", PlanSnapshot.From(plan, category), now), request.RowVersion, cancellationToken);
    }

    public async Task Handle(DeletePlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await GetCurrentAsync(request.Id, request.RowVersion, cancellationToken);
        var category = await GetCategoryAsync(plan.CategoryId, plan.CategoryId, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        plan.Delete(now);
        await writer.SaveAsync(plan, new("deleted", PlanSnapshot.From(plan, category), now), request.RowVersion, cancellationToken);
    }

    private async Task<Plan> GetCurrentAsync(Guid id, byte[] version, CancellationToken cancellationToken)
    {
        var plan = await writer.FindActiveAsync(id, cancellationToken);
        if (plan is null || !plan.RowVersion.AsSpan().SequenceEqual(version))
            throw new PlanConflictException();
        return plan;
    }

    private async Task<Category> GetCategoryAsync(Guid id, Guid? currentCategory, CancellationToken cancellationToken)
    {
        var category = await writer.FindCategoryAsync(id, cancellationToken);
        if (category is null || (category.ArchivedAt.HasValue && category.Id != currentCategory))
            throw new PlanInputException("เลือกหมวดที่ยังเปิดใช้งาน");
        return category;
    }

    private static PlanDetails Validate(PlanDraft draft)
    {
        try
        {
            return new PlanDetails(draft.Title, draft.CategoryId, draft.StartsAt, draft.EndsAt, draft.Notes);
        }
        catch (PlanValidationException ex)
        {
            throw new PlanInputException(ex.Message);
        }
    }
}

public sealed class PlanQueryHandler(IPlanReader reader) :
    IRequestHandler<ListPlansQuery, IReadOnlyList<CalendarPlan>>,
    IRequestHandler<GetEditPlanQuery, EditablePlan?>,
    IRequestHandler<GetHistoryQuery, PlanHistory?>,
    IRequestHandler<GetCategoriesQuery, IReadOnlyList<CategoryOption>>
{
    public Task<IReadOnlyList<CalendarPlan>> Handle(ListPlansQuery request, CancellationToken cancellationToken)
    {
        var monday = BangkokCalendar.MondayOf(request.Date);
        var start = BangkokCalendar.ToUtc(monday.ToDateTime(TimeOnly.MinValue));
        var end = BangkokCalendar.ToUtc(monday.AddDays(7).ToDateTime(TimeOnly.MinValue));
        return reader.ListAsync(start, end, request.IncludeDeleted, cancellationToken);
    }

    public Task<EditablePlan?> Handle(GetEditPlanQuery request, CancellationToken cancellationToken) =>
        reader.GetEditAsync(request.Id, cancellationToken);

    public Task<PlanHistory?> Handle(GetHistoryQuery request, CancellationToken cancellationToken) =>
        reader.GetHistoryAsync(request.Id, cancellationToken);

    public Task<IReadOnlyList<CategoryOption>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken) =>
        reader.GetCategoriesAsync(cancellationToken);
}
