# Handoff: rich text, links and nested tooltips (client)

Status 2026-12-13: merged in PRs 153, 154, 157, 179. Cem approved the look from screenshots in /mnt/project-files/rich-text/.

## What it does
- Game terms are coloured links: goods, towns, works (arts), methods, houses, Acts, glossary terms.
- Hover a link (or any control with a tooltip) → a card after 0.25 s. Keep hovering → it **locks** at 1.1 s (a gilt rule fills along the foot, then the border goes 2 px ink and a gilt pin appears). A locked card takes the mouse; links inside open further cards, recursively (Paradox style). Unlocked cards close when the cursor leaves the source; locked ones 0.35 s after the cursor leaves them and their children. Middle-click locks at once; Esc or a click outside closes all.
- Click a link: good → Intelligence › Goods (trends and outlook); `pricebook:` → Price-Current; house → Intelligence › Houses; town/term/arts/method/act → Compendium.
- **Every ordinary `TooltipText` in the game is shown as a rich card**, with goods, towns and glossary terms auto-linked. Godot's own tooltip is switched off (`client/project.godot`: `gui/timers/tooltip_delay_sec=100000`).

## Files (client/scripts/RichText/)
| File | Role |
|---|---|
| `Rich.cs` | Markup → RichTextLabel (`Rich.Label`), link inks, `Rich.Auto` auto-linker, `RichLabel` (meta hover/click → Tips) |
| `Tips.cs` | CanvasLayer (layer 120) with the card stack: delays, lock, survival rules, card style, native-tooltip polling, headless debug |
| `Main.RichText.cs` | partial Main: `InitRichText()` (called once in `Main._Ready`), card content per link kind, click routing, name lookup, auto-link term list |
| `LinkedFlow.cs` | Build folio's inputs → works → outputs diagram with hoverable/clickable goods and works (subclass of graphics' `FlowDiagram`; hit-test mirrors its layout) |

## How to use
- **Rich text:** `Rich.Label("Turns [good:raw_cotton] into [good:cotton_yarn], using [method:water_frame].", size, color)`.
  Keys: `[good:id]` `[town:id]` `[term:carriage]` (glossary term, any case) `[arts:<building type or arts id>]` `[method:<technology id>]` `[house:<firm id>]` `[act:<act id>]` `[pricebook:<good>|text]`. `|text` overrides the shown text; otherwise the name is looked up (goods lower-case). Other BBCode (`[b]`, `[color=#…]`) passes through. Labels wrap; in an HBox give them a `CustomMinimumSize.X`.
- **Plain text, auto-linked:** `Rich.Label(Rich.Auto(text))`. Links goods, towns and glossary terms at their first mention, longest match first.
- **Any control:** `Tips.Attach(control, "markup")` or `Tips.Attach(control, () => (title, body))`. Or set `TooltipText`: plain text → auto-linked card; `"@good:x"` → that link's card and a left click follows it; `"~good:x"` → card only (the control keeps its own click, e.g. a folio row).
- **Rows:** `Folio.AddRow(..., link: "good:x")`, `InfoRow(..., link:)` and `LedgerRow(..., link:)` colour the row name by kind and give the name and icon a `~` hover card; descriptors are auto-linked.
- **New link kind:** add the prefix to the regex and `Kind` in `Rich.cs`, its ink in `Rich.Ink`, then content in `TipContent` and routing in `FollowLink` (Main.RichText.cs).
- **New glossary term:** add it to `GlossaryPage.Terms` (client/scripts/Compendium/GlossaryPage.cs, `internal`). It is auto-linked everywhere and its definition is itself auto-linked (other terms become nested links).

## Look (graphics spec 2026-12-13)
- Link inks: goods Prussian #2F4F6F, glossary Madder #8E2F3A, towns Umber #7A5434, Acts #3A6A5D, methods/works InkSoft #5A4E44 italic, houses Ink. Green/red never used for links (kept for the house's own results; the goods card price line is Prussian).
- Underline: always a faint (60%) rule in the link ink; full ink rule on hover. Spec asked for dotted; Godot draws it solid.
- Card: PaperLight fill, 1 px Ink border with a PaperEdge inner rule 5 px inside, 6 px soft shadow, radius 0, padding 16/12, title Caslon Bold 18 in the kind ink, max width 420 (×scale). Locked: 2 px Ink border + gilt pin.
- Fonts in cards come from Main's theme (Tips root copies it).

## Type scale
- `Ui.Scale(size) = max(size,12) × 1.25` (PR 179; 1.3 was "marginally too big", 1.2 too small). All panel sizes are written at the old 15 pt base. `Ui.Caps` default 12. Rich text body default 17 (`Rich.Body`).
- Theme default font size (tabs, buttons, dropdowns) is still 18 and was not changed.

## Checks
- Headless: `--tip good:cotton_yarn,arts:spinning_mill,term:carriage@150,120` opens a locked chain; `--mouse x,y;x,y` warps the real cursor to each point for 2 s (real hover/lock path; needs xvfb). E.g. `--start merchant --advance 2 --view town --city manchester --plot riverside-3 --open build:spinning_mill --mouse "1135,414;1222,605" --frames 300 --screenshot /tmp/x.png`.
- `--overflow` must stay clean (the sidebar never scrolls sideways; Cem's rule).

## Known gaps / next
- Compendium pages (graphics-owned) don't use Rich text yet: their bodies could use `Rich.Auto`.
- News/Dispatch messages, Year in Review and popups are plain text: wrap with `Rich.Label(Rich.Auto(msg))`.
- Theme default font size (tabs/buttons) not scaled; Cem may want it to match.
- `act:` click goes to the Compendium politics page (no per-Act anchor there); `town:` click goes to Compendium towns (could select the town on the map instead).
- Traits/know-how (dynasty) have no link kind yet.
- Charts with per-point `_GetTooltip` re-open their card when the text changes as the mouse moves (no in-place update).
- Cem's rule: any screen/menu redesign needs his approval on a mock first.
