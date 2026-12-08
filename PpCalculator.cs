using osu.Game.Beatmaps.Formats;
using osu.Game.IO;
using osu.Game.Beatmaps;
using osu.Game.Online.API;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Scoring;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Osu.Objects;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Osu.Difficulty;

public static class PpCalculator
{
    public static double CalculateSs(string mapPath, string[] acronyms)
    {
        using var stream = File.OpenRead(mapPath);
        using var reader = new LineBufferedReader(stream);
        var beatmap = Decoder.GetDecoder<Beatmap>(reader).Decode(reader);
        var working = new MapFile(beatmap);
        var ruleset = new OsuRuleset();

        Mod[] mods = acronyms.Select(a => new APIMod { Acronym = a }.ToMod(ruleset)).ToArray();

        var playable = working.GetPlayableBeatmap(ruleset.RulesetInfo, mods);
        var difficulty = ruleset.CreateDifficultyCalculator(working).Calculate(mods);
        var statistics = new Dictionary<HitResult, int>
    {
        { HitResult.Great, playable.HitObjects.Count },
        { HitResult.Ok, 0 },
        { HitResult.Meh, 0 },
        { HitResult.Miss, 0 }
    };

        if (!acronyms.Contains("CL"))
        {
            statistics[HitResult.LargeTickMiss] = 0;
            statistics[HitResult.SliderTailHit] = playable.HitObjects.Count(x => x is Slider);
        }

        var score = new ScoreInfo(playable.BeatmapInfo, ruleset.RulesetInfo)
        {
            Accuracy = 1.0,
            MaxCombo = playable.GetMaxCombo(),
            Statistics = statistics,
            Mods = mods
        };
        var performance = ruleset.CreatePerformanceCalculator()!.Calculate(score, difficulty);
        return performance.Total;
    }
    public static NcResult CalculateNoChoke(string mapPath, string[] acronyms, PlayStats stats)
    {
        using var stream = File.OpenRead(mapPath);
        using var reader = new LineBufferedReader(stream);
        var beatmap = Decoder.GetDecoder<Beatmap>(reader).Decode(reader);
        var working = new MapFile(beatmap);
        var ruleset = new OsuRuleset();

        Mod[] mods = acronyms.Select(a => new APIMod { Acronym = a }.ToMod(ruleset)).ToArray();

        var playable = working.GetPlayableBeatmap(ruleset.RulesetInfo, mods);
        var difficulty = ruleset.CreateDifficultyCalculator(working).Calculate(mods);
        var osuDiff = (OsuDifficultyAttributes)difficulty;
        var statistics = new Dictionary<HitResult, int>

    {
        { HitResult.Great, stats.Count300 + stats.CountMiss},
        { HitResult.Ok, stats.Count100 },
        { HitResult.Meh, stats.Count50 },
        { HitResult.Miss, 0 }
    };

        if (!acronyms.Contains("CL"))
        {
            statistics[HitResult.LargeTickMiss] = 0;
            statistics[HitResult.SliderTailHit] = playable.HitObjects.Count(x => x is Slider);
        }
        int great = stats.Count300 + stats.CountMiss;
        int ok = stats.Count100;
        int meh = stats.Count50;
        int totalHits = great + ok + meh;
        int mapCombo = playable.GetMaxCombo();
        var score = new ScoreInfo(playable.BeatmapInfo, ruleset.RulesetInfo)
        {
            Accuracy = (300 * great + 100 * ok + 50 * meh) / (300.0 * totalHits), 
            MaxCombo = mapCombo,
            Statistics = statistics,
            Mods = mods
        };
        var performance = ruleset.CreatePerformanceCalculator()!.Calculate(score, difficulty);
        NcResult result = new NcResult();
        result.Pp = performance.Total;
        result.MaxCombo = mapCombo;
        result.Aim = osuDiff.AimDifficulty;
        result.Speed = osuDiff.SpeedDifficulty;
        return result;
    }
}
