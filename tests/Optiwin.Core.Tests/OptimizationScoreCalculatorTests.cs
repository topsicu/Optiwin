using Optiwin.Core.Editions.Win10;
using Optiwin.Core.Editions.Win11;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;
using Xunit;

namespace Optiwin.Core.Tests;

public class OptimizationScoreCalculatorTests
{
    [Fact]
    public void Calculate_ComputesAccuratePercentAndSafeRecommendationsOnly()
    {
        var module = new Win10EditionModule();
        var tweaks = module.GetTweaks();
        var safePresetIds = module.GetBuiltInPresets()[0].TweakStates
            .Where(kv => kv.Value)
            .Select(kv => kv.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var noneApplied = tweaks.Select(t => new TweakLiveState
        {
            Definition = t,
            IsCurrentlyApplied = false,
            DesiredApplied = false
        }).ToList();

        var zeroScore = OptimizationScoreCalculator.Calculate(module, noneApplied);
        Assert.Equal(0, zeroScore.ScorePercent);
        Assert.Equal(0, zeroScore.AppliedSafeCount);
        Assert.True(zeroScore.TotalSafeCount > 0);
        Assert.Equal(5, zeroScore.TopRecommendations.Count);
        Assert.All(zeroScore.TopRecommendations, r =>
        {
            Assert.Equal(RiskLevel.Safe, r.RiskLevel);
            Assert.Contains(r.Id, safePresetIds);
        });

        var allApplied = tweaks.Select(t => new TweakLiveState
        {
            Definition = t,
            IsCurrentlyApplied = true,
            DesiredApplied = true
        }).ToList();

        var fullScore = OptimizationScoreCalculator.Calculate(module, allApplied);
        Assert.Equal(100, fullScore.ScorePercent);
        Assert.Equal(fullScore.TotalSafeCount, fullScore.AppliedSafeCount);
        Assert.Empty(fullScore.TopRecommendations);
    }

    [Fact]
    public void Calculate_WorksForWin11ModuleToo()
    {
        var module = new Win11EditionModule();
        var states = module.GetTweaks().Select(t => new TweakLiveState
        {
            Definition = t,
            IsCurrentlyApplied = t.Id == "priv-diagnostic-telemetry",
            DesiredApplied = t.Id == "priv-diagnostic-telemetry"
        }).ToList();

        var result = OptimizationScoreCalculator.Calculate(module, states);
        Assert.InRange(result.ScorePercent, 1, 99);
        Assert.Equal(1, result.AppliedSafeCount);
        Assert.DoesNotContain(result.TopRecommendations, r => r.Id == "priv-diagnostic-telemetry");
    }
}
