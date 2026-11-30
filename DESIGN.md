# StayBar design system

The rules every surface follows: the bar, the dock, widgets, popups, menus, Settings and the gallery. Code: `Design.cs` (themes, type, motion, materials), `Icons.cs` (the icon set), `Viz.cs` and `Views.cs` (widget visuals), `Gfx` in `Config.cs` (shapes, gauges).

## Direction
Quiet, airy, exact: Liquid Glass on macOS Tahoe and iOS 26, not a dashboard. **Less chrome, more light.** Things are separated by space, soft shadow and light, never by outlines. The craft goes into a few moments: the clock, the album art, the data drawn as light (rings, areas, lines). Everything else stays out of the way.

## Shape
- **One shape: the squircle** (`Gfx.Squircle`, iOS continuous corners, 60 % smoothing). Every rounded thing uses it; pills get round ends by themselves.
- Radii: island and dock = 0.42 × their height. Controls 8. Cards in windows 14. Inner = outer − padding, never below 4.

## Structure
- **No box per widget.** Widgets sit directly on the glass, or share an **island**: one soft capsule of lighter glass that groups neighbors (`Widget.Island`). A separator or spacer starts a new island.
- On the glass, without an island: the clock, Start, Search, single-icon buttons, toggles and the app icons.
- The dock is one island; inside it, groups are split by spacing and a faint hairline, nothing else.

## Size and spacing
- 4 px grid (`u.F`). Bar height: icon + 18 (48 at the default 30 px icons). Island padding 4 vertical. Gap 6 between items, 12 between islands.
- Inside widgets: 10 to the island's edge, 8 between a visual and its text, 2 between a caption and its value.
- **A widget is as wide as what it draws** (`Widget.Fitted`): its layout is measured off screen at the size it was designed for, then trimmed to the columns it uses + 10 each side + one figure of headroom (so 9 % → 100 % never clips). A widget that cuts its own short value with an ellipsis gets a little more room (up to 36 px in S, 56 in M / L); a long title stays cut. Widths only grow within a session, so values never make a widget jump. Graphs and sliders that fill their room keep it. Check with `--selftest widths`.

## Type: Segoe UI Variable (falls back to Segoe UI)
| Role | Face | Size × `u.F` | Use |
|---|---|---|---|
| Hero number | Display Semibold | clock: 0.6 × icon + 3 | the clock |
| Figure | Display Semibold, tight tracking | 15 | numbers in widgets |
| Big light | Display Light | 19+ | large temperatures, flyout heroes |
| Label | Text Semibold | 11.5 | names, titles |
| Body | Text | 11.5 | text |
| Caption | Small | 10, secondary ink | the quiet line above a value |

Two weights per screen at most. Sentence case. Numbers are tabular. No bold-everywhere.

**Crisp text, one path** (`Gfx.Text` / `Gfx.TextIn`, measured in `--selftest crisp`): every surface draws text through these. They switch the pixel offset off for text (`Gfx.Prep`'s `PixelOffsetMode.Half` put glyphs half a pixel off the grid: the root cause of the soft tooltips, Search field and preview titles), snap the origin to a whole device pixel through any translate or scale, and lay single lines out by hand (no fractional centring). Fonts are sized in whole pixels (`Gfx.Px`). Glass surfaces use grayscale `AntiAliasGridFit` (`Gfx.PrepText`), never ClearType on per-pixel alpha and never `SystemDefault`; opaque Settings controls keep ClearType like the Windows labels next to them. The gallery draws each preview at its own scale instead of scaling text afterwards.

## Icons (`Icons.cs`)
Drawn, never from an icon font: one stroke (about 1.5 px at 18 px, `Icons.StrokeFor`), round caps and joins, a 24 px grid, outlines with small solid details, like SF Symbols. Ink colors only (primary or secondary); state is shown by the accent on the thing that is on, not on every icon. The old Segoe code points map to the set (`Gfx.Glyph` → `Icons.Draw`).

## Color
Each theme: a neutral base, ink in three steps (primary, secondary, faint), **one accent** (live, on, selected) and **one data color** (`Palette.Data2`, the second series in charts). Warnings: `Gfx.Warn`, `Gfx.Bad`, `Gfx.Good`, toned to sit inside the palette. Colors in widgets come from the theme, the wallpaper (adaptive glass) or the content itself (album art, weather sky), never a random bright hue. Data is drawn as light: a soft glow under rings and lines (`Viz.GlowLine`, `Viz.GlowArc`).

## Liquid Glass (`LiquidGlass.cs`)
Clear, bright and alive: what is behind the bar, blurred (about 14 px), saturated (+40 %), a little brighter, and **bent at the rim** like the edge of a thick lens (the outer 16 px sample from just outside the shape). A very light tint; over a bright backdrop the ink turns dark (`Palette.ForBackdrop`, from the measured brightness behind the bar, with hysteresis).
- **Glass quality** (Look > Advanced; Automatic follows the performance mode): **High** = software glass from a 1/3-scale grab of the screen behind the bar (a background thread; one-row change check about 3 times a second, a full grab only when it changed, at most 15 a second while something moves); **Standard** = the Windows blur, kept clear (the wallpaper's hue, thin) with a refraction band at the rim made once from the wallpaper; **Off** = solid.
- The light on top is the same for both (`LiquidGlass.Decorate`): a faint sheen top to bottom, a soft inner glow just inside the rim, a bright 1 px rim facing away from the screen edge with a glint toward the top left, a softer rim opposite, and (Standard) a caustic line under the top edge. Glass and light are cached bitmaps per size; a paint blits them.
- Popups, menus and tooltips get the same light over their (clearer) acrylic; the Settings sidebar is a lighter pane of the same glass.
- High excludes the bar, its glass window and its tooltips from screen capture (else it would see itself): screenshots and screen sharing show what is behind the bar.

## Depth and light (three levels)
1. **The glass**: blur + tint (leaning toward the wallpaper), a faint specular band at the top, a 1 px hairline rim: bright on the top edge, nearly nothing at the bottom. Liquid Glass: see above.
2. **Islands and controls**: a lighter layer of the same glass, the same top-bright hairline, a large soft shadow at low opacity.
3. **Popups, menus, previews, the hover cell**: their own glass window or a light cell, the deepest shadow.

Hover = more light (a soft cell or a brighter rim) and a 1 px lift. Press = 96 % scale. Idle things are still.

## Motion
- Springs (`Motion.Spring`, stiffness 380, damping 0.72) for hover, press and the dock width; the app icons keep their magnify wave (`MagnifyScale`, gaussian falloff, unchanged).
- Numbers count to their new value (`Tween`, ease-out expo, 260 ms, only for changes over 3 %).
- Live widgets breathe on the 500 ms main tick (weather drift, aurora, a slow pulse on a running timer) and animate fully only while hovered (`RepaintMs` while the mouse is on them). Popups and menus rise 6 px into place.
- The animation timer runs only while something moves.
- **Low energy** (`Energy.cs`): hover is a quick linear 80 ms ease (no springs), numbers jump to their value (no tweens), no rise on popups, the aurora stands still, no tile shadows or hover glows. It must still look finished: same layout, type and icons (see `selftest-low.png`).

## Themes (keys unchanged)
| Key | Name | Base | Island | Accent rule |
|---|---|---|---|---|
| `liquid` | Liquid Glass (default) | live refracted glass (High) or clear Windows blur (Standard); dark ink on bright backdrops | white 9 %, bright rim | user accent, lifted (darkened over a bright backdrop) |
| `glass` | Frosted | dense frost | white 7 % | user accent |
| `aurora` | Aurora | dark glass + three drifting lights | dark glass | aurora's middle hue; data = its first |
| `graphite` | Matte | solid graphite | one step lighter, no rim | user accent, softened |
| `midnight` | Midnight | black | near black, crisp hairline | user accent, full strength |
| `light` | Light | porcelain frost | white 70 %, soft shadow | user accent, darkened to read on white |
| `neon` | Ember | warm smoked glass | warm glass | ember amber |

## Words (plain language)
Every label is what a person wants, in their words: "Hide the bar until I point at the edge", not "smart hide reveal"; "left / middle / right of the bar", not zones; "space reserved for the bar", not AppBar. One short sentence per hint, no internal names, no tiers or slots. Menus: an icon and a plain name per row, 5-6 rows, most used first, rare things in "More options".

## Anti-slop checklist (check every render)
- [ ] No uniform dark box per widget; most things sit on the glass or share an island
- [ ] No Segoe glyph icons in the UI; every icon is from `Icons`, one stroke weight
- [ ] No thick or bright borders; hairlines only, top-bright
- [ ] No gradient that isn't light (sheen, glow, the content's own color)
- [ ] No emoji as icons or decoration
- [ ] One accent per widget at most; data uses the accent and `Data2`, warnings only for warnings
- [ ] Type: Segoe UI Variable roles above; no bold everywhere; captions quiet
- [ ] Spacing on the 4 px grid; padding is generous inside, the bar itself is slim
- [ ] Every corner is a squircle
- [ ] Nothing moves when nothing changed, and nothing loops forever
- [ ] Text is equally sharp everywhere (`selftest-crisp.png`), drawn through `Gfx.Text` / `TextIn`
- [ ] No widget wider than what it shows (`--selftest widths`)
- [ ] Would it look at home next to macOS Tahoe?
- [ ] Hover is a soft wash of the ink, never a solid accent bar; the accent marks what is on or chosen (checks, the selected style)
- [ ] Colour says something: a battery is ink at rest and only green / amber / red when charging / low / almost empty
- [ ] Text fields on glass are wells (`FlyoutField.Well`): the glass's own colour lifted a little, with a hairline; never a fixed near-black slab
- [ ] A control never squeezes its label: wide choices go under the label (`Row` stacks them), and no page scrolls sideways
- [ ] One primary button per screen; repeated actions are quiet
- [ ] Lists you rearrange are shown as the thing itself (the Widgets page's `LayoutBoard`: lanes of chips you drag), not rows of arrow buttons
- [ ] The gallery groups by category with a quiet icon per category (`GalleryForm.IconOf`); widgets lie on the glass with no tile and no glow
- [ ] Icons are one colour, the ink (weather, Start, notes, sun and moon included); colour only for state (on, warning, charging) and for content (album art, app icons)
- [ ] No glows or halos behind things (`Viz.Halo` draws nothing); album art keeps only a faint wash of its own colour
- [ ] One radius per level (ai-design-check `one-surface-radius`): every card-level surface in Settings is `Card.Radius` (12 px x scale); inside a rounded box the radius is the outer minus the padding
- [ ] The default accent is a calm blue, not sky cyan (`no-neon-cyan`); cyan stays one of the choices
- [ ] Text is never cut off to fit (`text-not-clipped`): descriptions wrap, gallery tiles are as wide as their name
- [ ] No list strung on middle dots in captions (`no-middot-lists`): "Now in Room 12, until 16:55"; no exclamation marks in copy
