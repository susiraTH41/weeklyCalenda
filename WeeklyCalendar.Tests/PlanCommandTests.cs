using WeeklyCalendar.Application;
using WeeklyCalendar.Domain;
using Xunit;

namespace WeeklyCalendar.Tests;

public sealed class PlanCommandTests
{
    private static readonly Guid CategoryId = Guid.CreateVersion7();
    private static readonly DateTime Now = new(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc);
    private static readonly PlanDraft Draft = new("  ออกกำลังกาย  ", CategoryId, Now.AddDays(2),
        Now.AddDays(2).AddHours(1), "  เดินเร็ว  ");
    private readonly FakeWriter writer = new();

    private PlanCommandHandler Handler => new(writer, new FixedClock(Now));

    [Fact]
    public async Task Create_trims_fields_and_records_first_snapshot_with_version_seven_id()
    {
        var id = await Handler.Handle(new CreatePlanCommand(Draft), CancellationToken.None);

        var plan = Assert.IsType<Plan>(writer.Plan);
        var change = Assert.IsType<PlanChange>(writer.Change);
        Assert.Equal(id, plan.Id);
        Assert.Equal(7, id.Version);
        Assert.Equal("ออกกำลังกาย", plan.Title);
        Assert.Equal("เดินเร็ว", plan.Notes);
        Assert.Equal("created", change.Action);
        Assert.Equal(Now, change.RecordedAt);
        Assert.Equal(plan.Title, change.Snapshot.Title);
        Assert.Equal("สุขภาพ", change.Snapshot.CategoryName);
        Assert.Null(writer.ExpectedVersion);
    }

    [Theory]
    [InlineData("empty-title")]
    [InlineData("long-title")]
    [InlineData("long-notes")]
    [InlineData("empty-category")]
    [InlineData("non-utc")]
    [InlineData("same-end")]
    [InlineData("end-before-start")]
    public async Task Create_rejects_invalid_draft_before_writing(string invalidField)
    {
        var invalid = invalidField switch
        {
            "empty-title" => Draft with { Title = "  " },
            "long-title" => Draft with { Title = new string('x', Plan.TitleLimit + 1) },
            "long-notes" => Draft with { Notes = new string('x', Plan.NotesLimit + 1) },
            "empty-category" => Draft with { CategoryId = Guid.Empty },
            "non-utc" => Draft with { StartsAt = DateTime.SpecifyKind(Draft.StartsAt, DateTimeKind.Unspecified) },
            "same-end" => Draft with { EndsAt = Draft.StartsAt },
            "end-before-start" => Draft with { EndsAt = Draft.StartsAt.AddMinutes(-1) },
            _ => throw new ArgumentOutOfRangeException(nameof(invalidField))
        };

        await Assert.ThrowsAsync<PlanInputException>(() => Handler.Handle(new CreatePlanCommand(invalid), CancellationToken.None));
        Assert.Null(writer.Change);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Create_rejects_missing_and_archived_categories(bool archived)
    {
        writer.Category = archived ? MakeCategory(Now) : null;
        await Assert.ThrowsAsync<PlanInputException>(() => Handler.Handle(new CreatePlanCommand(Draft), CancellationToken.None));
        Assert.Null(writer.Change);
    }

    [Fact]
    public async Task Update_records_new_snapshot_and_passes_version_to_store()
    {
        var plan = SeedPlan();
        await Handler.Handle(new UpdatePlanCommand(plan.Id, plan.RowVersion, Draft with { Title = "วิ่ง" }),
            CancellationToken.None);

        var change = Assert.IsType<PlanChange>(writer.Change);
        Assert.Equal("updated", change.Action);
        Assert.Equal("วิ่ง", change.Snapshot.Title);
        Assert.Equal(Now, change.Snapshot.UpdatedAt);
        Assert.Equal(plan.RowVersion, writer.ExpectedVersion);
    }

    [Fact]
    public async Task Update_rejects_stale_version_before_changing_plan()
    {
        var plan = SeedPlan();
        await Assert.ThrowsAsync<PlanConflictException>(() => Handler.Handle(
            new UpdatePlanCommand(plan.Id, [1], Draft with { Title = "ใหม่" }), CancellationToken.None));
        Assert.Equal("เดิม", plan.Title);
        Assert.Null(writer.Change);
    }

    [Fact]
    public async Task Delete_records_soft_delete_snapshot_for_an_archived_category()
    {
        var plan = SeedPlan();
        writer.Category = MakeCategory(Now.AddDays(-1));
        await Handler.Handle(new DeletePlanCommand(plan.Id, plan.RowVersion), CancellationToken.None);

        var change = Assert.IsType<PlanChange>(writer.Change);
        Assert.Equal("deleted", change.Action);
        Assert.Equal(Now, plan.DeletedAt);
        Assert.Equal(Now, change.Snapshot.DeletedAt);
        Assert.Equal("เดิม", change.Snapshot.Title);
    }

    private Plan SeedPlan()
    {
        var plan = Plan.Create(new PlanDetails("เดิม", CategoryId, Draft.StartsAt, Draft.EndsAt, null), Now.AddDays(-1));
        writer.Plan = plan;
        return plan;
    }

    // Categories are materialized by EF Core in the app. Set their mapped properties for the fake store.
    private static Category MakeCategory(DateTime? archivedAt = null)
    {
        var category = new Category();
        typeof(Category).GetProperty(nameof(Category.Id))!.SetValue(category, CategoryId);
        typeof(Category).GetProperty(nameof(Category.Name))!.SetValue(category, "สุขภาพ");
        typeof(Category).GetProperty(nameof(Category.Color))!.SetValue(category, "#247C59");
        typeof(Category).GetProperty(nameof(Category.ArchivedAt))!.SetValue(category, archivedAt);
        return category;
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeWriter : IPlanWriter
    {
        public Plan? Plan { get; set; }
        public Category? Category { get; set; } = MakeCategory();
        public PlanChange? Change { get; private set; }
        public byte[]? ExpectedVersion { get; private set; }

        public Task<Plan?> FindActiveAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Plan?.Id == id && Plan.DeletedAt is null ? Plan : null);

        public Task<Category?> FindCategoryAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Category?.Id == id ? Category : null);

        public Task SaveAsync(Plan plan, PlanChange change, byte[]? expectedVersion, CancellationToken ct)
        {
            Plan = plan;
            Change = change;
            ExpectedVersion = expectedVersion;
            return Task.CompletedTask;
        }
    }
}
