// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Game.Audio;
using Rts.Sim.Core;
using static Rts.Game.Tests.Audio.AudioTestSupport;

namespace Rts.Game.Tests.Audio;

/// <summary>V-01: the unit voice bark data, the picker (rotation, cooldown, fallback), the director wiring and the setting.</summary>
public sealed class UnitBarkTests
{
    private static readonly string[] Factions = { "authority", "directorate", "left_behind", "expedition" };

    private static BarkTable Table() => BarkTable.Load(Path.Combine(AudioDir(), "barks.toml"));

    [Fact]
    public void Barks_toml_has_72_lines_18_per_faction_with_unique_ids_and_files()
    {
        BarkTable t = Table();
        Assert.Equal(72, t.Lines.Count);
        foreach (string f in Factions) Assert.Equal(18, t.Lines.Count(l => l.Faction == f));
        Assert.Equal(72, t.Lines.Select(l => l.Id).Distinct().Count());
        Assert.Equal(72, t.Lines.Select(l => l.File).Distinct().Count());
        foreach (string f in Factions)
            foreach (BarkSet s in Enum.GetValues<BarkSet>())
                foreach (BarkSituation sit in Enum.GetValues<BarkSituation>())
                    Assert.Equal(3, t.For(f, s, sit).Count());
        foreach (BarkLine l in t.Lines)
        {
            int words = l.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            Assert.InRange(words, 1, 4);
            Assert.Equal($"voice/barks/{l.Faction}/{l.Set.ToString().ToLowerInvariant()}_{l.Situation.ToString().ToLowerInvariant()}_{l.Id[^1]}.ogg", l.File);
        }
    }

    [Fact]
    public void Every_faction_and_set_has_a_voice_in_barks_json()
    {
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "tools", "voice", "barks.json")));
        var leaders = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "tools", "voice", "leaders.json")));
        var leaderVoices = leaders.RootElement.EnumerateObject().Select(p => p.Value.GetProperty("voice").GetString()).ToHashSet();
        foreach (string f in Factions)
            foreach (string s in new[] { "infantry", "vehicle" })
            {
                string? voice = doc.RootElement.GetProperty(f).GetProperty(s).GetProperty("voice").GetString();
                Assert.False(string.IsNullOrEmpty(voice));
                Assert.DoesNotContain(voice, leaderVoices);   // barks use voices the campaign leaders do not
            }
    }

    private sealed class Rig
    {
        public long Now = 10_000;
        public List<string> Played = new();
        public HashSet<string> Files;
        public UnitBarks Barks;

        public Rig(params string[] files)
        {
            Files = new HashSet<string>(files);
            Barks = new UnitBarks(Table(), Files.Contains, Played.Add, () => Now);
        }

        public static Rig AllFiles() => new(Table().Lines.Select(l => l.File).ToArray());
    }

    private static readonly BarkVoice AuthInf = new("authority", BarkSet.Infantry);

    [Fact]
    public void Lines_rotate_in_turn_and_wrap()
    {
        Rig r = Rig.AllFiles();
        var got = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(BarkResult.Played, r.Barks.TryBark(AuthInf, BarkSituation.Select));
            r.Now += UnitBarks.CooldownMs;
        }

        got.AddRange(r.Played);
        Assert.Equal(new[]
        {
            "voice/barks/authority/infantry_select_1.ogg", "voice/barks/authority/infantry_select_2.ogg",
            "voice/barks/authority/infantry_select_3.ogg", "voice/barks/authority/infantry_select_1.ogg",
        }, got);
    }

    [Fact]
    public void A_bark_inside_the_cooldown_is_dropped_whatever_its_voice()
    {
        Rig r = Rig.AllFiles();
        Assert.Equal(BarkResult.Played, r.Barks.TryBark(AuthInf, BarkSituation.Select));
        r.Now += UnitBarks.CooldownMs - 1;
        Assert.Equal(BarkResult.Dropped, r.Barks.TryBark(AuthInf, BarkSituation.Move));
        Assert.Equal(BarkResult.Dropped, r.Barks.TryBark(new BarkVoice("expedition", BarkSet.Vehicle), BarkSituation.Attack));
        Assert.Single(r.Played);
        r.Now += 1;
        Assert.Equal(BarkResult.Played, r.Barks.TryBark(AuthInf, BarkSituation.Move));
        Assert.Equal(2, r.Played.Count);
    }

    [Fact]
    public void Missing_files_fall_back_without_playing_or_logging()
    {
        Rig none = new();
        Assert.Equal(0, none.Barks.AvailableCount);
        Assert.Equal(BarkResult.NoVoice, none.Barks.TryBark(AuthInf, BarkSituation.Select));
        Assert.Empty(none.Played);
        Assert.Contains("no bark files yet", none.Barks.LoadSummary());

        // only the infantry select files exist: other voices and situations fall back, and a missing line is never chosen
        Rig some = new("voice/barks/authority/infantry_select_1.ogg", "voice/barks/authority/infantry_select_3.ogg");
        Assert.Equal(BarkResult.NoVoice, some.Barks.TryBark(AuthInf, BarkSituation.Move));
        Assert.Equal(BarkResult.NoVoice, some.Barks.TryBark(new BarkVoice("authority", BarkSet.Vehicle), BarkSituation.Select));
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(BarkResult.Played, some.Barks.TryBark(AuthInf, BarkSituation.Select));
            some.Now += UnitBarks.CooldownMs;
        }

        Assert.DoesNotContain("voice/barks/authority/infantry_select_2.ogg", some.Played);
        Assert.Equal(new[] { 1, 3, 1, 3 }, some.Played.Select(p => p.Contains("_1.") ? 1 : 3));
    }

    [Fact]
    public void The_setting_off_and_no_lead_unit_mean_no_voice()
    {
        Rig r = Rig.AllFiles();
        r.Barks.Lead = () => AuthInf;
        r.Barks.Enabled = false;
        Assert.Equal(BarkResult.NoVoice, r.Barks.TryBark(BarkSituation.Select));
        r.Barks.Enabled = true;
        Assert.Equal(BarkResult.Played, r.Barks.TryBark(BarkSituation.Select));
        r.Now += UnitBarks.CooldownMs;
        r.Barks.Lead = () => null;
        Assert.Equal(BarkResult.NoVoice, r.Barks.TryBark(BarkSituation.Select));
    }

    [Theory]
    [InlineData("infantry", BarkSet.Infantry)]
    [InlineData("vehicle", BarkSet.Vehicle)]
    [InlineData("ship", BarkSet.Vehicle)]
    [InlineData("air", BarkSet.Vehicle)]
    public void Ships_and_aircraft_use_the_vehicle_set(string cls, BarkSet set) =>
        Assert.Equal(new BarkVoice("directorate", set), BarkVoice.For(cls, "directorate"));

    [Fact]
    public void A_neutral_unit_has_no_voice() => Assert.Null(BarkVoice.For("infantry", null));

    private const string ClickBank = """
        [sound.click]
        file = "a.wav"
        [event.unit_select]
        sounds = ["click"]
        [event.move_ack]
        sounds = ["click"]
        """;

    [Fact]
    public void Select_plays_the_bark_instead_of_the_click_and_the_click_when_there_is_no_file()
    {
        // with files: the bark replaces the click
        var audio = new RecordingAudio();
        Rig r = Rig.AllFiles();
        r.Barks.Lead = () => AuthInf;
        long wall = 1000;
        var d = new AudioDirector(SoundBank.Parse(ClickBank), audio, new Random(1), () => null, null, () => wall, null, r.Barks);
        d.Notify(AudioEventKind.UnitSelect);
        Assert.Single(r.Played);
        Assert.Empty(audio.Sfx);

        // inside the bark cooldown the click still plays (the bark was dropped)
        wall += 100;
        r.Now += 100;
        d.Notify(AudioEventKind.UnitSelect);
        Assert.Single(r.Played);
        Assert.Single(audio.Sfx);

        // no files at all: only clicks
        var audio2 = new RecordingAudio();
        Rig none = new();
        none.Barks.Lead = () => AuthInf;
        var d2 = new AudioDirector(SoundBank.Parse(ClickBank), audio2, new Random(1), () => null, null, () => wall, null, none.Barks);
        d2.Notify(AudioEventKind.UnitSelect);
        Assert.Empty(none.Played);
        Assert.Single(audio2.Sfx);
    }

    [Fact]
    public void An_attack_order_says_an_attack_line_and_a_move_order_a_move_line()
    {
        Rig r = Rig.AllFiles();
        r.Barks.Lead = () => AuthInf;
        var audio = new RecordingAudio();
        var d = new AudioDirector(SoundBank.Parse(ClickBank), audio, new Random(1), () => null, null, () => 0, null, r.Barks);
        var move = new Command(5, 0, 7, CommandKind.Move, new EntityId(1, 1), EntityId.None, new CellCoord(2, 2), 0);
        var attack = move with { Kind = CommandKind.Attack, Sequence = 8 };
        d.Process(Frame(Snap(1), Snap(2)) with { Pending = new[] { move } });
        r.Now += UnitBarks.CooldownMs;
        d.Process(Frame(Snap(2), Snap(3)) with { Pending = new[] { move, attack } });
        Assert.Equal(new[] { "voice/barks/authority/infantry_move_1.ogg", "voice/barks/authority/infantry_attack_1.ogg" }, r.Played);
        Assert.Empty(audio.Sfx);
    }

    [Fact]
    public void The_unit_voices_setting_defaults_on_and_round_trips()
    {
        Assert.True(Settings.Default.UnitVoices);
        Assert.False(Settings.Parse((Settings.Default with { UnitVoices = false }).ToToml()).UnitVoices);
        Assert.True(Settings.Parse((Settings.Default with { UnitVoices = true }).ToToml()).UnitVoices);
        Assert.True(Settings.Parse("version = 2\n").UnitVoices);   // a file from before V-01
        Assert.Contains("unit_voices = true", Settings.Default.ToToml());
    }

    [Fact]
    public void The_generator_dry_run_lists_all_72_files_without_a_model()
    {
        string? python = null;
        foreach (string exe in new[] { "python3", "python" })
        {
            try
            {
                var probe = new System.Diagnostics.ProcessStartInfo(exe, "-I -c \"import sys; assert sys.version_info >= (3, 11)\"") { RedirectStandardOutput = true, RedirectStandardError = true };
                using System.Diagnostics.Process? p = System.Diagnostics.Process.Start(probe);
                if (p!.WaitForExit(20000) && p.ExitCode == 0)
                {
                    python = exe;
                    break;
                }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // not installed under this name
            }
        }

        if (python is null) { Assert.False(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("CI")), "Python 3.11+ is required on CI for this test"); return; }
        string script = Path.Combine(RepoRoot(), "tools", "voice", "kokoro_batch.py");
        var psi = new System.Diagnostics.ProcessStartInfo(python, $"-I \"{script}\" --barks --dry-run") { RedirectStandardOutput = true, RedirectStandardError = true };
        using System.Diagnostics.Process proc = System.Diagnostics.Process.Start(psi)!;
        string output = proc.StandardOutput.ReadToEnd();
        proc.StandardError.ReadToEnd();
        Assert.True(proc.WaitForExit(60000));
        Assert.Equal(0, proc.ExitCode);
        Assert.Contains("done: 72 bark files in scope", output);
        int listed = output.Split('\n').Count(l => l.StartsWith("would make data/audio/voice/barks/", StringComparison.Ordinal));
        int existing = Table().Lines.Count(l => File.Exists(Path.Combine(AudioDir(), l.File)));
        Assert.Equal(72 - existing, listed);   // none exist yet: 72 listed; after generation: 0 listed
    }
}
