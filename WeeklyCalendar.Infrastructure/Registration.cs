using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WeeklyCalendar.Application;

namespace WeeklyCalendar.Infrastructure;

public static class Registration
{
    public static IServiceCollection AddCalendarStorage(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<CalendarDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<CalendarStore>();
        services.AddScoped<IPlanReader>(services => services.GetRequiredService<CalendarStore>());
        services.AddScoped<IPlanWriter>(services => services.GetRequiredService<CalendarStore>());
        return services;
    }
}
