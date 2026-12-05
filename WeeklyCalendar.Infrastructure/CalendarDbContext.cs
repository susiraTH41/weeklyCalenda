using Microsoft.EntityFrameworkCore;
using WeeklyCalendar.Domain;

namespace WeeklyCalendar.Infrastructure;

internal sealed class CalendarDbContext(DbContextOptions<CalendarDbContext> options) : DbContext(options)
{
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<PlanRevision> Revisions => Set<PlanRevision>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var category = modelBuilder.Entity<Category>();
        category.ToTable("categories");
        category.HasKey(x => x.Id);
        category.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        category.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        category.Property(x => x.Color).HasColumnName("color").HasMaxLength(7).IsRequired();
        category.Property(x => x.ArchivedAt).HasColumnName("archived_at").HasColumnType("datetime2");
        // Literal UUID v7 values keep subsequent migrations deterministic.
        category.HasData(
            new { Id = Guid.Parse("019ab000-0000-7000-8000-000000000001"), Name = "งาน", Color = "#5363C5" },
            new { Id = Guid.Parse("019ab000-0000-7000-8000-000000000002"), Name = "สุขภาพ", Color = "#247C59" },
            new { Id = Guid.Parse("019ab000-0000-7000-8000-000000000003"), Name = "ส่วนตัว", Color = "#A34375" },
            new { Id = Guid.Parse("019ab000-0000-7000-8000-000000000004"), Name = "การเรียนรู้", Color = "#9A531D" });

        var plan = modelBuilder.Entity<Plan>();
        plan.ToTable("plans", table =>
        {
            table.HasCheckConstraint("CK_plans_end_after_start", "[ends_at] > [starts_at]");
            table.HasCheckConstraint("CK_plans_title", "LEN(TRIM([title])) > 0");
        });
        plan.HasKey(x => x.Id);
        plan.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        plan.Property(x => x.Title).HasColumnName("title").HasMaxLength(Plan.TitleLimit).IsRequired();
        plan.Property(x => x.CategoryId).HasColumnName("category_id");
        plan.Property(x => x.StartsAt).HasColumnName("starts_at").HasColumnType("datetime2");
        plan.Property(x => x.EndsAt).HasColumnName("ends_at").HasColumnType("datetime2");
        plan.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(Plan.NotesLimit);
        plan.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime2");
        plan.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime2");
        plan.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime2");
        plan.Property(x => x.RowVersion).HasColumnName("row_version").IsRowVersion();
        plan.HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        plan.HasIndex(x => new { x.DeletedAt, x.StartsAt }).IncludeProperties(x => x.EndsAt)
            .HasDatabaseName("IX_plans_week");

        var revision = modelBuilder.Entity<PlanRevision>();
        revision.ToTable("plan_revisions", table =>
        {
            table.HasCheckConstraint("CK_plan_revisions_number", "[revision_no] > 0");
            table.HasCheckConstraint("CK_plan_revisions_action", "[action] IN ('created','updated','deleted')");
            table.HasCheckConstraint("CK_plan_revisions_snapshot", "ISJSON([snapshot]) = 1");
        });
        revision.HasKey(x => x.Id);
        revision.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        revision.Property(x => x.PlanId).HasColumnName("plan_id");
        revision.Property(x => x.Number).HasColumnName("revision_no");
        revision.Property(x => x.Action).HasColumnName("action").HasMaxLength(7).IsRequired();
        revision.Property(x => x.Snapshot).HasColumnName("snapshot").HasColumnType("nvarchar(max)").IsRequired();
        revision.Property(x => x.RecordedAt).HasColumnName("recorded_at").HasColumnType("datetime2");
        revision.HasOne<Plan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
        revision.HasIndex(x => new { x.PlanId, x.Number }).IsUnique().HasDatabaseName("UX_plan_revisions_number");
    }
}

internal sealed class PlanRevision
{
    public Guid Id { get; init; }
    public Guid PlanId { get; init; }
    public int Number { get; init; }
    public string Action { get; init; } = "";
    public string Snapshot { get; init; } = "";
    public DateTime RecordedAt { get; init; }
}
