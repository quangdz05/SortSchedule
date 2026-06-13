using SortSchedule.Domain.Entities;

namespace SortSchedule.Application.Abstractions.Services;

public interface IIncrementalScorer
{
    ScoreEvaluationResult EvaluateMoves(Schedule schedule, IEnumerable<(int lessonId, int? slotId, int? roomId)> moves);
}
