// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (c) RTS_2027 contributors. See LICENSE (incl. the MonoGame linking permission).
using Rts.Data;
using Rts.Data.MapGen;
using Rts.Sim.Map;
using Rts.Sim.Rules;
using Xunit.Abstractions;

namespace Rts.Sim.Tests.Map;

/// <summary>S47 A-06: the optional <c>[biome.&lt;key&gt;.layout2]</c> keys of biomes.toml (field placement and shell mix of layout 2). Defaults must not move any map.</summary>
public sealed class MapGenLayout2KeysTests
{
    private readonly ITestOutputHelper _out;

    /// <summary>Creates the test class.</summary>
    public MapGenLayout2KeysTests(ITestOutputHelper output) => _out = output;

    private static string ShippedText() => File.ReadAllText(BiomeCatalog.FindFile(AppContext.BaseDirectory)!);

    /// <summary>S51: the shipped file without its <c>[biome.&lt;key&gt;.layout2]</c> tables (D-350 F1) = the v6 defaults; tests that add a table
    /// start from this text (a second table of the same name would be a TOML error).</summary>
    private static string BaseText()
    {
        var keep = new List<string>(); bool skip = false;
        foreach (string line in ShippedText().Replace("\r", "").Split('\n'))
        {
            string t = line.Trim();
            if (t.StartsWith('[')) skip = t.EndsWith(".layout2]", StringComparison.Ordinal);
            if (!skip) keep.Add(line);
        }
        return string.Join('\n', keep);
    }

    private static IReadOnlyList<BiomeParams> BaseCatalog() => BiomeCatalog.Parse(BaseText(), "base.toml");

    /// <summary>S51 (D-350): the F1 table every biome ships with.</summary>
    private static readonly Layout2Fields F1Rust = new(10, 2, 4, 70, 40, 8, 2, MainDistSea: 7);

    private static MapGenParams P(Biome biome, ulong seed, int layout) => new(biome, MapSize.Medium, 2, seed) { Layout = layout };

    private static readonly Biome[] All = [Biome.RustBelt, Biome.GlassCoast, Biome.Mountains, Biome.AshPlains];

    [Fact]
    public void ShippedFile_HasTheF1Tables_AndTheDefaultsAreTheV6Values()
    {
        // S51 (D-350): every biome ships F1 (main_share 4, main_cells_pct 70, main_dist 10, main_dist_sea 7); the shell keys keep their defaults.
        Assert.Equal(F1Rust, BiomeCatalog.Layout2FieldsFor("rust_belt"));
        Assert.Equal(F1Rust, BiomeCatalog.Layout2FieldsFor("glass_coast"));
        Assert.Equal(F1Rust, BiomeCatalog.Layout2FieldsFor("ash_plains"));
        Assert.Equal(new Layout2Fields(10, 2, 4, 70, 40, 0, 7, MainDistSea: 7), BiomeCatalog.Layout2FieldsFor("mountains"));
        IReadOnlyList<BiomeParams> v6 = BaseCatalog();
        foreach (BiomeParams b in v6) Assert.Null(b.Layout2);
        Assert.Equal(new Layout2Fields(7, 2, 2, 100, 40, 8, 2), BiomeCatalog.Layout2FieldsFor(v6[(int)Biome.RustBelt]));
        Assert.Equal(new Layout2Fields(7, 2, 2, 100, 40, 8, 2), BiomeCatalog.Layout2FieldsFor(v6[(int)Biome.GlassCoast]));
        Assert.Equal(new Layout2Fields(7, 2, 2, 100, 40, 8, 2), BiomeCatalog.Layout2FieldsFor(v6[(int)Biome.AshPlains]));
        Assert.Equal(new Layout2Fields(7, 2, 2, 100, 40, 0, 7), BiomeCatalog.Layout2FieldsFor(v6[(int)Biome.Mountains]));
    }

    [Fact]
    public void Table_OverridesOnlyTheKeysItNames()
    {
        string text = BaseText() + "\n[biome.rust_belt.layout2]\nshell_soft = 12\nshell_gates2 = 0\nmain_share = 3\n";
        BiomeParams rb = BiomeCatalog.Parse(text, "test.toml")[(int)Biome.RustBelt];
        Assert.Equal(new Layout2Fields(7, 2, 3, 100, 40, 12, 0), rb.Layout2);
        Assert.Null(BiomeCatalog.Parse(text, "test.toml")[(int)Biome.GlassCoast].Layout2);
    }

    [Theory]
    [InlineData("shell_soft = 9\nshell_gates2 = 4", "must not exceed 12")]
    [InlineData("shell_soft = 13", "0..12")]
    [InlineData("main_bands = 3", "1..2")]
    [InlineData("bogus = 1", "unknown key")]
    public void Table_BadValues_AreListed(string body, string expected)
    {
        string text = BaseText() + "\n[biome.glass_coast.layout2]\n" + body + "\n";
        RulesException e = Assert.Throws<RulesException>(() => BiomeCatalog.Parse(text, "test.toml"));
        Assert.Contains(expected, e.Message);
    }

    [Fact]
    public void Mountains_CannotHaveASoftShell()
    {
        string text = BaseText() + "\n[biome.mountains.layout2]\nshell_soft = 2\n";
        Assert.Throws<RulesException>(() => BiomeCatalog.Parse(text, "test.toml"));
    }

    // Maps of the v6 defaults (no layout2 table; S51: the shipped file has F1 tables now, BaseText strips them): layout 1 and layout 2 hashes, Medium 2 players, seeds 1..3. Captured on the build before the keys existed.
    private static readonly Dictionary<(Biome, ulong, int), ulong> Pins = new()
    {
        [(Biome.RustBelt, 1UL, 1)] = 0xfe92ec9c0c814ad7UL,
        [(Biome.RustBelt, 1UL, 2)] = 0x4017fce729ea5ce1UL,
        [(Biome.RustBelt, 2UL, 1)] = 0xa8fd981eb7646a89UL,
        [(Biome.RustBelt, 2UL, 2)] = 0x41bd2be9c0883f57UL,
        [(Biome.RustBelt, 3UL, 1)] = 0xbd985eb70916e100UL,
        [(Biome.RustBelt, 3UL, 2)] = 0x845072feb12f97ccUL,
        [(Biome.GlassCoast, 1UL, 1)] = 0xec88b4536169df69UL,
        [(Biome.GlassCoast, 1UL, 2)] = 0x4ef0ec4581a06608UL,
        [(Biome.GlassCoast, 2UL, 1)] = 0xd67eb8d9c2c125e2UL,
        [(Biome.GlassCoast, 2UL, 2)] = 0xe7ed5a22f19cd507UL,
        [(Biome.GlassCoast, 3UL, 1)] = 0xbf391b8f67f72cafUL,
        [(Biome.GlassCoast, 3UL, 2)] = 0xf52319829a967822UL,
        [(Biome.Mountains, 1UL, 1)] = 0x0a869ef4b9a595b8UL,
        [(Biome.Mountains, 1UL, 2)] = 0x27eb00e3bf5eb38aUL,
        [(Biome.Mountains, 2UL, 1)] = 0x506df3d697f05091UL,
        [(Biome.Mountains, 2UL, 2)] = 0xa6d013ba59fdd2acUL,
        [(Biome.Mountains, 3UL, 1)] = 0xee2497e936f9c14bUL,
        [(Biome.Mountains, 3UL, 2)] = 0x020b764349df90daUL,
        [(Biome.AshPlains, 1UL, 1)] = 0x9c8d5a61c87e9a24UL,
        [(Biome.AshPlains, 1UL, 2)] = 0xa18a905be08ca5b7UL,
        [(Biome.AshPlains, 2UL, 1)] = 0x6f2fcf64cfa64d73UL,
        [(Biome.AshPlains, 2UL, 2)] = 0x0c0a96f2f5049053UL,
        [(Biome.AshPlains, 3UL, 1)] = 0xc80739dbe1783374UL,
        [(Biome.AshPlains, 3UL, 2)] = 0xe624cea6d574ab8bUL,
    };

    [Fact]
    public void Defaults_LeaveEveryLayout1AndLayout2MapUnchanged()
    {
        foreach (Biome b in All)
            for (ulong seed = 1; seed <= 3; seed++)
                foreach (int layout in new[] { 1, 2 })
                {
                    ulong h = MapHasher.Compute(MapGenerator.Generate(P(b, seed, layout), BaseCatalog()[(int)b]));   // S51: the v6 defaults, without the shipped F1 tables
                    if (Pins.Count == 0) _out.WriteLine($"        [(Biome.{b}, {seed}UL, {layout})] = 0x{h:x16}UL,");
                    else Assert.Equal(Pins[(b, seed, layout)], h);
                }
        Assert.NotEmpty(Pins);
    }

    [Fact]
    public void WidthKeys_ParseAndDefaultToZero()
    {
        Assert.Equal(0, BiomeCatalog.Layout2FieldsFor(BaseCatalog()[(int)Biome.RustBelt]).LaneExtra);
        string text = BaseText() + "\n[biome.rust_belt.layout2]\nlane_extra = 8\ngate_extra = 6\ndeck_extra = 4\n";
        Layout2Fields f = BiomeCatalog.Parse(text, "test.toml")[(int)Biome.RustBelt].Layout2!;
        Assert.Equal(new Layout2Fields(7, 2, 2, 100, 40, 8, 2, 8, 6, 4), f);
    }

    [Theory]
    [InlineData("lane_extra = 9", "0..8")]
    [InlineData("lane_extra = -1", "0..8")]
    [InlineData("gate_extra = 7", "0..6")]
    [InlineData("deck_extra = 5", "0..4")]
    public void WidthKeys_OutOfRange_AreListed(string body, string expected)
    {
        string text = BaseText() + "\n[biome.ash_plains.layout2]\n" + body + "\n";
        RulesException e = Assert.Throws<RulesException>(() => BiomeCatalog.Parse(text, "test.toml"));
        Assert.Contains(expected, e.Message);
    }

    private static MapData Gen(string body, Biome b, ulong seed, int layout)
    {
        var biomes = BiomeCatalog.Parse(BaseText() + $"\n[biome.{BiomeCatalog.For(b).Key}.layout2]\n{body}\n", "test.toml");
        return MapGenerator.Generate(P(b, seed, layout), biomes[(int)b]);
    }

    [Fact]
    public void LaneExtra_ChangesLayout2Only()
    {
        int changed = 0;
        foreach (Biome b in All)
            for (ulong seed = 1; seed <= 3; seed++)
            {
                Assert.Equal(Pins[(b, seed, 1)], MapHasher.Compute(Gen("lane_extra = 4", b, seed, 1)));
                if (MapHasher.Compute(Gen("lane_extra = 4", b, seed, 2)) != Pins[(b, seed, 2)]) changed++;
            }
        Assert.True(changed > 0);
    }

    [Fact]
    public void MaxWidths_GenerateOnEveryBiome_Size96()
    {
        foreach (Biome b in All)
            for (ulong seed = 1; seed <= 6; seed++)
            {
                Assert.NotNull(Gen("lane_extra = 8\ngate_extra = 6\ndeck_extra = 4", b, seed, 2));
            }
    }

    [Fact]
    public void MainDistSea_ParsesAndOnlyChangesExpeditionMaps()
    {
        Assert.Equal(0, BiomeCatalog.Layout2FieldsFor(BaseCatalog()[(int)Biome.RustBelt]).MainDistSea);
        Layout2Fields f = BiomeCatalog.Parse(BaseText() + "\n[biome.rust_belt.layout2]\nmain_dist_sea = 6\n", "test.toml")[(int)Biome.RustBelt].Layout2!;
        Assert.Equal(6, f.MainDistSea);
        RulesException e = Assert.Throws<RulesException>(() => BiomeCatalog.Parse(BaseText() + "\n[biome.rust_belt.layout2]\nmain_dist_sea = 21\n", "test.toml"));
        Assert.Contains("0..20", e.Message);
        int changed = 0;
        foreach (Biome b in All)
            for (ulong seed = 1; seed <= 3; seed++)
            {
                Assert.Equal(Pins[(b, seed, 2)], MapHasher.Compute(Gen("main_dist_sea = 10", b, seed, 2)));   // no Expedition: unchanged
                var biomes = BiomeCatalog.Parse(BaseText() + $"\n[biome.{BiomeCatalog.For(b).Key}.layout2]\n", "test.toml");
                MapGenParams sea = P(b, seed, 2) with { OceanEdges = OceanEdges.North | OceanEdges.South };
                var plain = MapGenerator.Generate(sea, biomes[(int)b]);
                var withKey = MapGenerator.Generate(sea, BiomeCatalog.Parse(BaseText() + $"\n[biome.{BiomeCatalog.For(b).Key}.layout2]\nmain_dist_sea = 10\n", "test.toml")[(int)b]);
                if (MapHasher.Compute(plain) != MapHasher.Compute(withKey)) changed++;
            }
        Assert.True(changed > 0);
    }
}
