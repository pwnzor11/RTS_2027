// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
#if DEBUG
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Rts.Game.Controls;
using Rts.Game.DevNotes;
using Rts.Game.Input;
using Xunit.Abstractions;

namespace Rts.Game.Tests.DevNotes;

/// <summary>S66-DEVCHAT: the pure logic of the developer-note window (Debug builds only; the code does not exist in Release).</summary>
public sealed class DevNoteTests : IDisposable
{
    private readonly ITestOutputHelper _out;
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "devnote_tests_" + Guid.NewGuid().ToString("N"));

    public DevNoteTests(ITestOutputHelper output)
    {
        _out = output;
        Directory.CreateDirectory(_dir);
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    private static InputFrame Frame(string text = "", Keys[]? now = null, Keys[]? before = null, MouseState? mouse = null, MouseState? prev = null) =>
        new(new KeyboardState(now ?? Array.Empty<Keys>()), new KeyboardState(before ?? Array.Empty<Keys>()), mouse ?? new MouseState(), prev ?? new MouseState(), text);

    private static readonly Rectangle SendBox = new(100, 100, 50, 20);
    private static readonly Rectangle CancelBox = new(40, 100, 50, 20);

    // --- text model ---

    [Fact]
    public void Text_keeps_printable_characters_and_drops_control_ones()
    {
        var t = new DevNoteText();
        Assert.Equal(3, t.Append("a\tb\nc\r\u0008"));
        Assert.Equal("abc", t.Value);
    }

    [Fact]
    public void Text_stops_at_the_limit_and_backspace_deletes_one()
    {
        var t = new DevNoteText();
        t.Append(new string('x', DevNoteText.MaxChars + 50));
        Assert.Equal(DevNoteText.MaxChars, t.Length);
        Assert.True(t.Backspace());
        Assert.Equal(DevNoteText.MaxChars - 1, t.Length);
        Assert.False(new DevNoteText().Backspace());
    }

    [Fact]
    public void Text_wraps_at_spaces_and_breaks_a_word_wider_than_the_line()
    {
        var t = new DevNoteText();
        t.Append("the tank stops moving aaaaaaaaaaaaaaaa");
        IReadOnlyList<string> lines = t.Wrap(10, s => s.Length);
        Assert.All(lines, l => Assert.True(l.Length <= 10, l));
        Assert.Equal("thetankstopsmovingaaaaaaaaaaaaaaaa", string.Concat(lines).Replace(" ", ""));   // nothing lost
        Assert.Equal("the tank", lines[0]);
        Assert.Single(new DevNoteText().Wrap(10, s => s.Length));
    }

    // --- log tail ---

    [Fact]
    public void Log_filter_keeps_error_lines_in_any_case_and_at_most_twenty()
    {
        var lines = new List<string> { "ok", "2026 ERR Exception: boom", "all fine", "load FAILED for x", "a fail here", "Error." };
        Assert.Equal(new[] { "2026 ERR Exception: boom", "load FAILED for x", "a fail here", "Error." }, DevNoteLogTail.Filter(lines));
        var many = Enumerable.Range(0, 30).Select(i => "error " + i).ToList();
        IReadOnlyList<string> kept = DevNoteLogTail.Filter(many);
        Assert.Equal(20, kept.Count);
        Assert.Equal("error 10", kept[0]);
        Assert.Equal("error 29", kept[^1]);
    }

    [Fact]
    public void Log_filter_only_looks_at_the_last_200_lines()
    {
        var lines = new List<string> { "error old" };
        lines.AddRange(Enumerable.Range(0, 200).Select(i => "info " + i));
        Assert.Empty(DevNoteLogTail.Filter(lines));
    }

    [Fact]
    public void Log_read_never_throws_on_a_missing_file_and_reads_a_real_one()
    {
        Assert.Empty(DevNoteLogTail.Read(Path.Combine(_dir, "nope.log")));
        string log = Path.Combine(_dir, "a.log");
        File.WriteAllLines(log, new[] { "x", "boom exception", "y" });
        Assert.Equal(new[] { "boom exception" }, DevNoteLogTail.Read(log));
    }

    // --- paths ---

    [Fact]
    public void Repo_root_is_found_by_walking_up_to_the_solution_file()
    {
        string deep = Path.Combine(_dir, "repo", "src", "Game", "bin", "Debug");
        Directory.CreateDirectory(deep);
        File.WriteAllText(Path.Combine(_dir, "repo", DevNotePaths.RootMarker), "");
        Assert.Equal(Path.Combine(_dir, "repo"), DevNotePaths.FindRepoRoot(deep));
        Assert.Equal(Path.Combine(_dir, "repo", ".devnotes"), DevNotePaths.NotesFolder(deep, "unused"));
    }

    [Fact]
    public void Without_a_repo_the_notes_go_to_a_devnotes_folder_under_the_fallback_root()
    {
        string lone = Path.Combine(_dir, "lone");
        Directory.CreateDirectory(lone);
        // the temp folder itself is not inside a repository, so the walk finds nothing
        if (DevNotePaths.FindRepoRoot(lone) is not null) return;   // a machine whose temp folder sits in a checkout: nothing to prove
        Assert.Equal(Path.Combine("fallback", "devnotes"), DevNotePaths.NotesFolder(lone, "fallback"));
    }

    [Fact]
    public void Stem_is_the_local_time_and_a_second_note_in_the_same_second_gets_a_suffix()
    {
        var t = new DateTime(2026, 12, 17, 14, 25, 30);
        Assert.Equal("20261217_142530", DevNotePaths.Stem(t));
        Assert.Equal("20261217_142530", DevNotePaths.FreeStem(_dir, t));
        File.WriteAllText(Path.Combine(_dir, "20261217_142530.json"), "{}");
        Assert.Equal("20261217_142530_2", DevNotePaths.FreeStem(_dir, t));
        File.WriteAllText(Path.Combine(_dir, "20261217_142530_2.png"), "");
        Assert.Equal("20261217_142530_3", DevNotePaths.FreeStem(_dir, t));
    }

    // --- JSON ---

    private static DevNoteContext SampleContext() => new("GameScreen",
        new DevNoteScene("skirmish", null, "Rust Belt", "RustBelt", 12345UL, 12345UL, 4, 2, "Authority", 1840),
        new DevNoteCamera(34.5, 20.0, 1.0),
        new[] { new DevNoteUnit("tank_heavy", "#12g1", 33, 21) },
        new DevNoteCell(36, 19));

    [Fact]
    public void Json_has_the_agreed_keys_in_order_and_null_processed()
    {
        var local = new DateTimeOffset(2026, 12, 17, 14, 25, 30, TimeSpan.FromHours(-6));
        string json = DevNoteWriter.ToJson(DevNoteWriter.Build("20261217_142530", local, "the harvester gets stuck", "0.1.0+abc1234", SampleContext(),
            new[] { "2026-12-17 14:25:01 ERR boom" }));
        _out.WriteLine(json);
        using JsonDocument doc = JsonDocument.Parse(json);
        string[] keys = doc.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
        Assert.Equal(new[] { "id", "created", "status", "note", "screenshot", "build", "screen", "scene", "camera", "selection", "cursor_cell", "recent_errors", "processed" }, keys);
        Assert.Equal("new", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("2026-12-17T14:25:30-06:00", doc.RootElement.GetProperty("created").GetString());
        Assert.Equal("20261217_142530.png", doc.RootElement.GetProperty("screenshot").GetString());
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("processed").ValueKind);
        JsonElement scene = doc.RootElement.GetProperty("scene");
        Assert.Equal("skirmish", scene.GetProperty("kind").GetString());
        Assert.Equal(JsonValueKind.Null, scene.GetProperty("mission_id").ValueKind);
        Assert.Equal(1840, scene.GetProperty("tick").GetInt32());
        Assert.Equal("tank_heavy", doc.RootElement.GetProperty("selection")[0].GetProperty("type").GetString());
        Assert.Equal(36, doc.RootElement.GetProperty("cursor_cell").GetProperty("x").GetInt32());
    }

    [Fact]
    public void Save_writes_the_png_first_then_the_json_and_never_overwrites()
    {
        var local = new DateTimeOffset(2026, 12, 17, 14, 25, 30, TimeSpan.Zero);
        string folder = Path.Combine(_dir, ".devnotes");
        var order = new List<string>();
        string a = DevNoteWriter.Save(folder, local, "one", "dev", SampleContext(), Array.Empty<string>(), p =>
        {
            order.Add("png:" + Path.GetFileName(p) + ":json=" + File.Exists(Path.ChangeExtension(p, ".json")));
            File.WriteAllText(p, "png");
        });
        string b = DevNoteWriter.Save(folder, local, "two", "dev", SampleContext(), Array.Empty<string>(), p => File.WriteAllText(p, "png"));
        Assert.Equal("20261217_142530", a);
        Assert.Equal("20261217_142530_2", b);
        Assert.Equal("png:20261217_142530.png:json=False", order[0]);
        Assert.True(File.Exists(Path.Combine(folder, a + ".json")) && File.Exists(Path.Combine(folder, b + ".png")));
        Assert.Empty(Directory.GetFiles(folder, "*.tmp"));
        using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, b + ".json")));
        Assert.Equal("two", doc.RootElement.GetProperty("note").GetString());
    }

    [Fact]
    public void An_empty_note_is_still_saved()
    {
        string json = DevNoteWriter.ToJson(DevNoteWriter.Build("s", DateTimeOffset.Now, "", "dev", DevNoteContext.ForScreen("MainMenuScreen"), Array.Empty<string>()));
        using JsonDocument doc = JsonDocument.Parse(json);
        Assert.Equal("", doc.RootElement.GetProperty("note").GetString());
        Assert.Equal("menu", doc.RootElement.GetProperty("scene").GetProperty("kind").GetString());
    }

    // --- window input ---

    [Fact]
    public void The_first_frame_text_is_dropped_so_the_opening_key_cannot_land_in_the_note()
    {
        var c = new DevNoteController();
        c.Step(Frame("`"), SendBox, CancelBox);
        c.Step(Frame("hi"), SendBox, CancelBox);
        Assert.Equal("hi", c.Note.Value);
    }

    [Fact]
    public void Enter_sends_Esc_cancels_and_the_buttons_work()
    {
        var c = new DevNoteController();
        c.Step(Frame(), SendBox, CancelBox);
        Assert.Equal(DevNoteAction.Send, c.Step(Frame(now: new[] { Keys.Enter }), SendBox, CancelBox));
        Assert.Equal(DevNoteAction.Cancel, c.Step(Frame(now: new[] { Keys.Escape }), SendBox, CancelBox));
        var down = new MouseState(110, 105, 0, ButtonState.Pressed, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
        Assert.Equal(DevNoteAction.Send, c.Step(Frame(mouse: down), SendBox, CancelBox));
        var downCancel = new MouseState(50, 105, 0, ButtonState.Pressed, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
        Assert.Equal(DevNoteAction.Cancel, c.Step(Frame(mouse: downCancel), SendBox, CancelBox));
    }

    [Fact]
    public void Typing_and_held_backspace_edit_the_note()
    {
        var c = new DevNoteController();
        c.Step(Frame(), SendBox, CancelBox);
        c.Step(Frame("abcd"), SendBox, CancelBox);
        c.Step(Frame(now: new[] { Keys.Back }), SendBox, CancelBox);
        Assert.Equal("abc", c.Note.Value);
        for (int i = 0; i < KeyRepeat.DelayFrames + 2 * KeyRepeat.IntervalFrames; i++) c.Step(Frame(now: new[] { Keys.Back }), SendBox, CancelBox);
        Assert.Equal("", c.Note.Value);
    }

    [Fact]
    public void The_window_consumes_all_input_so_nothing_below_reacts_and_Esc_cannot_open_the_pause_menu()
    {
        var c = new DevNoteController();
        var down = new MouseState(5, 5, 120, ButtonState.Pressed, ButtonState.Pressed, ButtonState.Pressed, ButtonState.Released, ButtonState.Released);
        var up = new MouseState(5, 5, 0, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
        InputFrame input = Frame("wasd", new[] { Keys.W, Keys.Escape, Keys.Space, Keys.F1 }, null, down, up);
        c.Step(input, SendBox, CancelBox);
        c.Step(input, SendBox, CancelBox);
        Assert.Empty(input.Text);
        foreach (Keys k in new[] { Keys.W, Keys.Escape, Keys.Space, Keys.F1 })
        {
            Assert.False(input.Pressed(k));
            Assert.False(input.IsDown(k));
        }

        Assert.False(input.LeftDown);
        Assert.False(input.LeftPressed);
        Assert.False(input.RightDown);
        Assert.False(input.RightPressed);
        Assert.False(input.MiddleDragging);
        Assert.False(input.MiddlePressed);
        Assert.Equal(0, input.WheelDelta);
    }

    // --- the key ---

    [Fact]
    public void The_dev_key_is_not_a_game_key_and_cannot_be_rebound_onto()
    {
        Assert.True(DevNoteHost.IsDevKey(Keys.Pause));
        Assert.True(DevNoteHost.IsDevKey(Keys.Scroll));
        Assert.False(DevNoteHost.IsDevKey(Keys.OemTilde));   // Backquote is "cycle subtype" in GameKeys
        foreach (ActionInfo info in GameKeys.Infos)
        {
            Assert.NotEqual(KeyChord.Of(Keys.Pause), info.DefaultChord);
            Assert.NotEqual(KeyChord.Of(Keys.Scroll), info.DefaultChord);
        }

        Assert.False(KeyBindings.IsBindable(Keys.Scroll));
    }

    // --- thumbnail ---

    [Fact]
    public void Downscale_averages_blocks_and_keeps_the_proportions()
    {
        var src = new Color[4 * 2];
        for (int i = 0; i < src.Length; i++) src[i] = i % 4 < 2 ? new Color(100, 0, 0) : new Color(0, 200, 0);
        (int w, int h, Color[] px) = DevNoteCapture.Downscale(src, 4, 2, 2);
        Assert.Equal((2, 1), (w, h));
        Assert.Equal(new Color(100, 0, 0), px[0]);
        Assert.Equal(new Color(0, 200, 0), px[1]);
        (int w2, int h2, _) = DevNoteCapture.Downscale(src, 4, 2, 100);
        Assert.Equal((4, 2), (w2, h2));   // never enlarged
    }
}
#endif
