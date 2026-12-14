using Optiwin.Core.Editions;
using Optiwin.Core.Models;

namespace Optiwin.Core.Engine;

public sealed record OptimizationScoreResult(
    int ScorePercent,
    int AppliedSafeCount,
    int TotalSafeCount,
    IReadOnlyList<TweakDefinition> TopRecommendations);

public static class OptimizationScoreCalculator
{
    public static OptimizationScoreResult Calculate(
        IWindowsEditionModule edition,
        IReadOnlyList<TweakLiveState> liveStates)
    {
        var safePreset = edition.GetBuiltInPresets().FirstOrDefault();
        if (safePreset is null || liveStates.Count == 0)
        {
            return new OptimizationScoreResult(100, 0, 0, Array.Empty<TweakDefinition>());
        }

        var baselineIds = safePreset.TweakStates
            .Where(kv => kv.Value)
            .Select(kv => kv.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var safeStates = liveStates
            .Where(s => s.Definition.RiskLevel == RiskLevel.Safe && baselineIds.Contains(s.Definition.Id))
            .ToList();

        if (safeStates.Count == 0)
        {
            return new OptimizationScoreResult(100, 0, 0, Array.Empty<TweakDefinition>());
        }

        var appliedCount = safeStates.Count(s => s.IsCurrentlyApplied);
        var scorePercent = (int)Math.Round(appliedCount * 100.0 / safeStates.Count);

        var recommendations = safeStates
            .Where(s => !s.IsCurrentlyApplied)
            .Select(s => s.Definition)
            .Take(5)
            .ToList();

        return new OptimizationScoreResult(
            scorePercent,
            appliedCount,
            safeStates.Count,
            recommendations);
    }
}
