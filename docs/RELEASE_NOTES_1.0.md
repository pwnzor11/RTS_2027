# 40 Years After 1.0

## What is in 1.0

**Four factions.** Each one plays differently.

- Continental Reconstruction Authority (Authority)
- Directorate of the Interior (Directorate)
- The Left Behind
- Overseas Expedition (Expedition)

**85 units.** The newest four answer what each faction lacked: the Authority's Autocannon Car and the Directorate's Flail Crawler break up infantry swarms, the Left Behind's Pike Crew
and the Expedition's Lance Team stop tanks from the first tier. Eight more types close the remaining gaps: every faction can now find
submarines or burrowers, the Authority has mobile anti-air and a Shore Battery, the Directorate a Storm Dirigible against fleets, the Left Behind the Long Sling Rig that
out-ranges turrets, and the Expedition the Breacher against concrete.

**Campaigns.** There is a tutorial. Each faction has a campaign of 12 main missions. Two steps in each campaign offer an
alternative mission, option B.

**Skirmish against AI.** Play with two to four players, with AI opponents. The AI has five difficulty tiers: 1 Recruit, 2 Regular, 3 Veteran, 4 Elite and 5 Commissar. A skirmish starts at tier 2 (Regular), and a campaign mission starts at tier 3 (Veteran).
From tier 2 the AI uses engineers, transports, scouts, walls and upgrades on generated maps, and a beaten AI surrenders.
An optional LLM commander can run the AI's strategy and talk in character. You supply your own API key for it.

**LAN multiplayer.** Up to four human players on a home network. See the LAN section of the
[install guide](../README.md#install-and-play).

**Map generator.** Four biomes: Rust Belt, Glass Coast, Mountains and Ash Plains. Three sizes: 64, 96 and 128 cells
square.

**Field Manual.** A 156-page game booklet in [`field_manual/RTS_2027_Field_Manual.pdf`](field_manual/RTS_2027_Field_Manual.pdf),
with a two-page quick-reference card beside it.

**Unit voices.** Units answer when you select them and when you order a move or an attack. Settings > Unit voices turns them off.

**Radio voices.** Every campaign mission has voiced radio lines.

**Tanker Run.** In the Directorate's option B mission, three Sappers can board a tanker in the west-shore shallows.

**No sound device.** If the game finds no sound device, the main menu says so. Plugging the device in clears the line; sound returns after a restart.

**Quality of life.** A "Storage full" alert, colour-blind health bars, hiding the sidebar, an idle army button, and "Play again (same settings, new seed)" after a skirmish.

## Install

Follow [Install and play](../README.md#install-and-play) in the README. It covers the installer, the zip, where your
files are kept, and LAN setup.

## Known issues

- The installer and the .exe are unsigned, so Windows SmartScreen warns when you run them.
- LAN play has been tested between machines on a home network. The Windows Firewall prompt and Wi-Fi play are still
  being checked by the owner.
- Balance: every pairing of factions is within 35-65 % at each of the five AI tiers as the mean of its maps. Single maps can lean much further. On the optional Zoned map style some Directorate against Expedition AI games last longer than 50 minutes.
- On the few hand-made skirmish maps the AI plays a simpler game than on generated ones.
- Saves and replays from development builds before 1.0 do not load in 1.0.

## Saves between versions

Campaign progress always carries over to new versions. Saved games and replays only work in the version that made
them; another version tells you so when you try to open one.

## Credits and licence

40 Years After is free software under the GNU General Public License version 3. Third-party credits are in
[`CREDITS.md`](CREDITS.md) and [`../THIRD_PARTY_NOTICES.md`](../THIRD_PARTY_NOTICES.md).
