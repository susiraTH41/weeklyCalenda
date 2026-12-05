namespace WeeklyCalendar.Domain;

public sealed class Plan
{
    public const int TitleLimit = 200;
    public const int NotesLimit = 4000;

    private Plan() { }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = "";
    public Guid CategoryId { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static Plan Create(PlanDetails details, DateTime now)
    {
        var plan = new Plan { Id = Guid.CreateVersion7(), CreatedAt = now };
        plan.Update(details, now);
        return plan;
    }

    public void Update(PlanDetails details, DateTime now)
    {
        EnsureActive();
        Title = details.Title;
        CategoryId = details.CategoryId;
        StartsAt = details.StartsAt;
        EndsAt = details.EndsAt;
        Notes = details.Notes;
        UpdatedAt = now;
    }

    public void Delete(DateTime now)
    {
        EnsureActive();
        DeletedAt = UpdatedAt = now;
    }

    private void EnsureActive()
    {
        if (DeletedAt.HasValue)
            throw new InvalidOperationException("แผนนี้ถูกลบแล้ว");
    }
}

public sealed class PlanDetails
{
    public string Title { get; }
    public Guid CategoryId { get; }
    public DateTime StartsAt { get; }
    public DateTime EndsAt { get; }
    public string? Notes { get; }

    public PlanDetails(string? title, Guid categoryId, DateTime startsAt, DateTime endsAt, string? notes)
    {
        title = title?.Trim();
        notes = notes?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > Plan.TitleLimit)
            throw new PlanValidationException("กรอกชื่อแผนความยาวไม่เกิน 200 ตัวอักษร");
        if (categoryId == Guid.Empty)
            throw new PlanValidationException("เลือกหมวดของแผน");
        if (startsAt.Kind != DateTimeKind.Utc || endsAt.Kind != DateTimeKind.Utc || endsAt <= startsAt)
            throw new PlanValidationException("เวลาจบต้องอยู่หลังเวลาเริ่ม");
        if (notes?.Length > Plan.NotesLimit)
            throw new PlanValidationException("หมายเหตุต้องมีความยาวไม่เกิน 4,000 ตัวอักษร");

        Title = title;
        CategoryId = categoryId;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Notes = string.IsNullOrEmpty(notes) ? null : notes;
    }
}

public sealed class PlanValidationException(string message) : Exception(message);
