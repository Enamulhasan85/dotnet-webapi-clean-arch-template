using Microsoft.EntityFrameworkCore;
using Template.API.Extensions;
using Template.Application;
using Template.Infrastructure;

namespace Template.API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddApplicationServices();
            builder.Services.AddInfrastructureServices(builder.Configuration);
            builder.Services.AddWebApiServices(builder.Configuration);

            var app = builder.Build();

            // Seed the database with default users and roles
            await app.SeedDatabaseAsync();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseResponseCompression();

            app.UseCors();

            app.UseExceptionHandler("/error");

            app.UseRateLimiter();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            // Map SignalR hub for real-time notifications
            // app.MapHub<Template.Infrastructure.Hubs.NotificationHub>("/hubs/notifications");

            app.Run();
        }
    }
}
