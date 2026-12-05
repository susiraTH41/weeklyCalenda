using WeeklyCalendar.Web;
using WeeklyCalendar.Application;
using WeeklyCalendar.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddMediatR(config => config.RegisterServicesFromAssemblyContaining<CreatePlanCommand>());
builder.Services.AddCalendarStorage(builder.Configuration.GetConnectionString("Calendar")
    ?? throw new InvalidOperationException("ตั้งค่า ConnectionStrings:Calendar ก่อนเปิดแอป"));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapCalendarApi();
app.Run();
