using osu.Framework.Audio.Track;
using osu.Framework.Graphics.Textures;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Osu;
using osu.Game.Skinning;
using System;
using System.IO;

public class MapFile : WorkingBeatmap
{
    private readonly Beatmap beatmap;

    public MapFile(Beatmap beatmap) : base(beatmap.BeatmapInfo, null)
    {
        this.beatmap = beatmap;
        beatmap.BeatmapInfo.Ruleset = new OsuRuleset().RulesetInfo;
    }

    protected override IBeatmap GetBeatmap() => beatmap;
    public override Texture GetBackground() => throw new NotImplementedException();
    protected override Track GetBeatmapTrack() => throw new NotImplementedException();
    protected override ISkin GetSkin() => throw new NotImplementedException();
    public override Stream GetStream(string storagePath) => throw new NotImplementedException();
}