namespace SortSchedule.Application.Options;

public sealed class TabuSearchOptions
{
    public int TabuTenure { get; set; } = 50;

    public int MaxIterations { get; set; } = 3000;

    public int NeighborhoodSize { get; set; } = 100;

    public int? RandomSeed { get; set; }

    public int MinIterations { get; set; } = 300;

    public int IslandCount { get; set; } = 4;

    public bool EnableConsoleLog { get; set; } = true;
}
