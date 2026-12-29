using Microsoft.EntityFrameworkCore;
using PickleHub.Inventory.Extensions;
using PickleHub.Common.Middleware;

namespace PickleHub.Inventory;

public static class InventoryApp
{
    public static async Task<WebApplication> BuildAsync(string[] args, int port = 5005)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");

        builder.Services
            .AddDatabase(builder.Configuration)
            .AddRepositories()
            .AddMediator()
            .AddApplicationOptions(builder.Configuration)
            .AddInfrastructureServices(builder.Configuration)
            .AddHttpClients(builder.Configuration)
            .AddJwtAuthentication(builder.Configuration)
            .AddCorsPolicy(builder.Configuration)
            .AddMessageBus(builder.Configuration)
            .AddSwaggerWithJwt()
            .AddAuthorization(options =>
            {
                options.AddPolicy("ServiceClientPolicy", policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context =>
                        context.User.IsInRole("Admin") ||
                        context.User.IsInRole("ServiceClient") ||
                        context.User.HasClaim(c => (c.Type == "scope" || c.Type == "client_id" || c.Type == "role" || c.Type == System.Security.Claims.ClaimTypes.Role) &&
                                                   (c.Value.Contains("internal_service") || c.Value.Contains("ServiceClient") || c.Value.Contains("Admin"))));
                });
            })
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(
                    new System.Text.Json.Serialization.JsonStringEnumConverter());
            });

        var app = builder.Build();

        // Tự áp dụng migration khi khởi động (DB mới sẽ có đủ bảng)
        using (var scope = app.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<PickleHub.Inventory.Infrastructure.Persistence.InventoryDbContext>()
                .Database.MigrateAsync();
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseMiddleware<ExceptionHandlingMiddleware>();
        app.UseCors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        return app;
    }
}
