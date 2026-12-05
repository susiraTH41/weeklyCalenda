namespace WeeklyCalendar.Domain;

public sealed class Category
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Color { get; private set; } = "";
    public DateTime? ArchivedAt { get; private set; }
}
