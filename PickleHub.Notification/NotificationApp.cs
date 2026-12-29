using Microsoft.EntityFrameworkCore;
using PickleHub.Notification.Extensions;
using PickleHub.Notification.Infrastructure.Hubs;

namespace PickleHub.Notification;

public static class NotificationApp
{
    public static async Task<WebApplication> BuildAsync(string[] args, int port = 5009)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");

        builder.Services
            .AddDatabase(builder.Configuration)
            .AddNotificationServices()
            .AddMediator()
            .AddMessageBus(builder.Configuration)
            .AddJwtAuthentication(builder.Configuration)
            .AddSwaggerWithJwt()
            .AddControllers();

        var app = builder.Build();

        // Tự áp dụng migration khi khởi động (DB mới sẽ có đủ bảng)
        using (var scope = app.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<PickleHub.Notification.Infrastructure.Persistence.NotificationDbContext>()
                .Database.MigrateAsync();
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "PickleHub Notification API");
                c.RoutePrefix = "swagger";
            });
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHub<NotificationHub>("/hubs/notifications");

        return app;
    }
}
