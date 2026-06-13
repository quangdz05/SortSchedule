using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using SortSchedule.Application.Abstractions;

namespace SortSchedule.Infrastructure.Extensions;

public static class WebApplicationExtensions
{
    public static async Task SeedDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IDbSeeder>();
        await seeder.SeedAsync();
    }
}
