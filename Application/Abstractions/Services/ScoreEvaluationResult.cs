using SortSchedule.Domain.Common;
using SortSchedule.Domain.Entities;

namespace SortSchedule.Application.Abstractions.Services;

public sealed class ScoreEvaluationResult
{
    public HardSoftScore OriginalScore { get; init; }
    
    public HardSoftScore NewScore { get; init; }
    
    public HardSoftScore ScoreDelta => new(NewScore.HardScore - OriginalScore.HardScore, NewScore.SoftScore - OriginalScore.SoftScore);

    public List<ScheduleConflict> AddedConflicts { get; init; } = [];
    
    public List<ScheduleConflict> ResolvedConflicts { get; init; } = [];
}
