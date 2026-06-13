namespace SortSchedule.Application.Abstractions;

public interface IDbSeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}
