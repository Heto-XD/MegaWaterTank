# Mega Water Tank / 巨型水箱

A water-storage mod for **Probably Stolen** (Unity / Mono, official built-in ModLoader).
一个给《Probably Stolen》用的储水 mod（官方内置 ModLoader）。

当前版本：**0.17.1** · 2026-11-30  
适用游戏：**0.46D – 1.0**（公版 0.46D / 1.0.0.x）

- **Main tank + 24 insert cells** — 0.1 t (100 L) to start, 2.0 t at max, **50.0 t** fully loaded (4×6 cells)
- **Overflow / refill** — extra water automatically flows into the cells; the main tank pulls it back below 90% in machine-reserve mode
- **Machine reserve** — when installed in a Moisture Farm slot, it reserves the expected nightly output (Auto mode, 25 L cap) and refills afterwards
- **Reservoir mode** — optional global mode: keep the main tank at a 0–100% target (default 90%), moving excess to cells and refilling below the dead band
- **Filter slots** — 2×2 on the right; four 1-cell filters, top-left first, advanced filter background
- **Configurable** — numeric inputs with clamping; reservoir target, machine reserve amount, auto mode and all-day reserve
- **Real water** — hydroponics, purifiers and the water scanner recognise it through the vanilla rules
- **Vanilla-style item data** — container value 350 (tank) / 25 (cell), metal/plastic sounds, and it fits into any container the vanilla tank fits in
- **Sellable, with one exception** — the tank and cells can be sold like normal containers; the rent-day merchant will not buy these two custom items, so a huge tank cannot be used to dump bulk water on that buyer
- **Vanilla tooltip** — volume, quality and scanner results come from the vanilla water-container tooltip; the mod only appends a "Total" and a "Cells" line
- **Water tint** — the water colour follows the liquid inside, using the same computation as vanilla bottles
- **Phone ordering** — the "Hetao Water Co." contact (#21474836#) opens the service page; capacity expands +100 L per purchase (19 steps), no cooldown
- **Localisation** — Chinese / English / Russian

---

## Install

1. Make sure the game's own mod loader is active (the game ships with it; no MelonLoader needed).
2. Copy the `megatank` folder into `Probably Stolen\Mods\`:

```
Mods\megatank\
    MegaTank.dll
    manifest.xml
    Localization\
    Textures\
```

3. Start the game. The main menu **Modding** panel should list *巨型水箱 / Mega Water Tank*.

Uninstalling is safe: tanks left in a save become inert placeholder items, and the phone contact is removed automatically (the mod never stores it in the save).

## Compatibility

Tested together with Item Stacking, Container Manager, Item Details and Water Machine Fix.
Filled containers are frozen while stacked (same rule as vanilla liquid containers).
Item Details keeps its water analysis for ordinary bottles; this mod keeps its own tooltip for its two items.

> Stacked cells are skipped by reservoir/overflow because liquid is an absolute per-item amount. Split cells into single items before relying on reservoir mode.

## Build from source

Requires the .NET SDK and a copy of the game's `Managed\` folder for assembly references
(see `MegaTank.csproj` for the paths).

```bash
dotnet build MegaTank.csproj -c Release
dotnet run --project tests/PureCheck/PureCheck.csproj   # 58 pure-logic assertions
```

> The optional symbol check compares game API usage against a local decompiled copy
> (`-p:DecompDir=<path>`); it is skipped automatically when that copy is absent.

## License

**MPL 2.0** — see [`LICENSE`](LICENSE). Attribution and third-party notices are in [`NOTICE`](NOTICE).

A large part of this project (code, artwork and text) was produced with **generative AI
assistance** and then reviewed and play-tested by a human. Scope, quality notes and the
copyright position are described in [`AI-DISCLOSURE.md`](AI-DISCLOSURE.md).

## Credits / disclaimer

- *Probably Stolen* and its assets belong to Questing Goose Studio. This is an unofficial
  community mod, not affiliated with or endorsed by the developer. No game assets are
  redistributed, and no third-party libraries are bundled (`0Harmony` / `Newtonsoft.Json`
  come with the game).
- Workshop page: <https://steamcommunity.com/sharedfiles/filedetails/?id=3842872840>
