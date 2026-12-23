# Screens of Everlife

What is where, for building the Unity interface. All texts, values, enabled states and commands come from the classes in `Assets/Everlife/Game/Ui/`; this file only says how they are laid out. Sizes are interface pixels of the browser game (1280 × 720 is a small PC window). The original style sheet is `../src/ui/style.css`; `Ui.Tag` and `Ui.Style` are its element and class names.

## How the view uses it

1. Make a `GameSession` (your `IWorld`, `ISaveStore`, `IFigure`), then `new App(session)`.
2. `app.Resize(w, h, touch)` at the start and whenever the window changes. Set `app.Measure` to a function that gives the laid-out size of a `Ui` (last known size is fine).
3. Every frame: pass on pointer and keys to the session, call `app.Tick(realSeconds)`, then update the widgets.
4. Draw `app.Root`: one widget per `Ui`, in order, later ones on top. `Version` changes when the element's own values change, `KidsVersion` when its contents change. Skip `Hidden` ones.
5. When the player uses something, call `Tap()`, `Slide(v)`, `Switch(on)` or `Enter(text)` of that element (`Press`/`Release` for the camera buttons). An `Input` with `WhenDone` reports only after Enter or leaving the field. `Tap()` on a box counts only if the box itself was hit (dark area behind the game menu).
6. Set `app.ButtonFocused` and `app.PanelBusy` as their comments say, `app.Copy` for the clipboard.
7. A pointer over any widget belongs to the interface, everything else goes to `GameSession.PointerDown/Move/Up` (these also drive the editor's figure while `InStudio`).

When contents are replaced, keep the scroll position of boxes with the same `Style` (dock, tabs, lists, editor page, panel).

| `UiKind` | Widget |
|---|---|
| `Box` | container; Tag/Style decide the look (`b` bold, `small` grey and smaller, `h1`–`h4` headings, `p.hint` grey text, `span`, lists) |
| `Text` | text |
| `Button` | button with its `Kids` on it; `On` = selected, `Off` = greyed out, `Color` = colour of a swatch or ring of a portrait |
| `Icon` | line drawing `Icons.Shape[Icon]`, `Size` px, colour of the text |
| `Picture` | needs drawing: food, church, furniture, portrait, door/window, surface; cache by `Picture.Key` (portraits: redraw when looks, everyday clothes or age change) |
| `Badge` | filled drawing: heart (`Color` = mood) or logo |
| `Bar` | bar filled to `Number` percent, 9 px high, round ends |
| `Slider` | label left, `ValueText` right, slider under them |
| `Toggle` | label with grey `Note` under it, switch at the right |
| `Input`, `Area`, `Select`, `AnyColor` | typed text, longer text, list, colour picker |
| `Plan` | house from above: ground colour, `rects` in order, then `lines` with round ends |

**Look:** paper-white rounded cards (`Theme.Paper`, radius 18–26, soft shadow), dark green text (`Ink`), selected things are filled with `Leaf` and white text, unselected buttons `Tint`. Touch targets are at least 44 px. Rounded sans-serif font, 15 px times `OnTextScale`.

**Three layouts**
- **PC**: wider than 820 px and not a lying phone.
- **Lying phone** (`app.Low`: landscape, at most 520 px high): menus on the left, sheets and panels on the right, the house in the middle.
- **Narrow** (at most 820 px wide, not a lying phone; tablets held upright): panels and editor become sheets at the bottom. A *phone* held upright shows only the turn screen.

`GameSession.Camera.Lift` and `Side` already shift the picture so the middle of the house stays in the free part.

## Start

**Start screen** (`StartScreen`) – sky-to-meadow background. A column, 480 px, centred: heart-and-house logo with "Everlife", one sentence, "Folytatás" (only with a save) and "Új játék", saved games (name, day, members, money; bin button at the right of each), at the bottom a fold-out with a text box for a save code.
*Lying phone:* two columns, logo and sentence left, everything else right.

**Family** (`FamilyScreen`) – full page, 1000 px. Back button and title, family name, then cards (min. 168 px): round portrait 116 px, name, age, edit and bin. The last card, with a dashed edge, adds someone. "Tovább" stays at the bottom while scrolling.
*Lying phone:* portraits 92 px, less space.

**Home** (`HomeScreen`) – same page. Cards (min. 260 px) with floor plan (220 px high, on a phone 150), name, description, price; under them the empty plots.

**Turn screen** (`TurnScreen`) – covers everything on a phone held upright; a phone drawing that turns, and texts. The game stands still.

**Loading** (`Notices`) – a card in the middle.

## In the game (`App.Hud`)

`Hud.Note` is the mode (`elet`, `epites`, `vasarlas`, `csalad`, `beallitas`); `Hud.Style` contains `has-panel` while a panel is open.

| Part | PC | Lying phone | Narrow |
|---|---|---|---|
| Money, clock and day, four speed buttons (`TopBar`) | top left, in a row, 48 px pills | from the left menu on; clock and speeds hidden while building or shopping; speeds hidden with a panel open | top row |
| Menu, church, walls, follow (round) | top right, in a row | column at the top right; beside the sheet while building; hidden with a panel open | column under the top row, right |
| "Ugrás reggelig" (`Top.Skip`) | top middle under the pills, only at night when all sleep | same | same |
| Main buttons (`NavBar`) | bottom middle, a row, 84 × 56 each | full-height column at the left edge, 76 px | full width at the bottom |
| Portraits (`FaceStrip`) | bottom left above the main buttons; 56 px, the selected one 62, ring in the colour of the mood, name under it, half transparent when away | bottom left beside the main buttons | above the main buttons |
| Camera buttons (`CamPad`) | right edge, 130 px from the top: 2 × 2 buttons, view from above, a 104 px stick | column at the left beside the main buttons, no stick; hidden in life mode | row at the top left, no stick; hidden in life mode |
| Storeys (`LevelBox`) | left of the camera buttons, a column | beside the camera buttons (in their place in life mode) | top left |
| Messages (`Toasts`) | top left under the pills, 340 px, at most 4; green, yellow or red by kind (`jo`/`csalad`, `penz`, `rossz`) | only the newest 2 | across the top |

Camera buttons and storeys are hidden while a panel is open and in family and settings mode.

**Speech bubbles** (`Bubbles`) – above the heads. `X`, `Y` is the top left corner, `Number` where the tail is, from the left; at most 250 px wide.

**Small menu** (`PopupMenu`) – 290 px, near the tap (`View.X`, `View.Y`; call `Place()` once the size is known). Title with close and sometimes back, then lines of at least 48 px: label with an optional icon, a grey note under it. Greyed-out lines have the reason as note. Scrolls above 46% of the height. Used by `ObjectMenu`, `PersonMenu` (groups first, then topics), `GroundMenu`, `GuestMenu`, `StageMenu`.

**Boxes in the middle** (`Modal`) – everything behind is darkened. 460 px: confirm, help, game menu, naming a baby, doing something together. 620 px: church (two cards with pictures side by side, then who goes). 760 px: cooking (portion sizes, dishes in groups as tiles of min. 112 px that scroll, cost and buttons stay at the bottom).
*Lying phone:* up to 560 px wide (church and cooking as above, as far as they fit), buttons stay visible at the bottom; the church picture is beside its text.

## Panels (`Panel`)

PC: at the right, 390 px, from under the top row to above the main buttons. Lying phone: right, full height, `min(400, 48%)`. Narrow: sheet at the bottom, 62% high, the main buttons are hidden. Header with title and close; the rest scrolls.

- **Person** (`SimPanel`): portrait and name in the header. Heart, mood, what they are doing, number; big buttons for contact and taking control; tabs. *State:* queue as chips (tap to cancel), six needs with icon, bar and number, reasons of the mood (+ green, − red), switch for free will. *Relationships:* portrait, name, kind, bars. *Work/School*, *Skills* (bars), *Personality*.
- **Mail** (`MailPanel`): letters as cards, coloured edge by kind, button for paying or thanking.
- **Family** (`FamilyPanel`): members with portrait and buttons, adding, those remembered, family tree as a nested list.
- **Settings** (`SettingsPanel`): sections with segmented buttons, switches and sliders.

## Shopping and building (`Dock`)

PC: a sheet above the main buttons, centred, at most 940 px wide and about half the height; 560 px while furniture is in hand or chosen. Lying phone: column at the right, `min(350, 43%)`, full height; lists become grids (tiles min. 92 px, surfaces 76 px), tools 4 in a row without prices. Narrow: full width at the bottom, colours in one scrolling row.

- **Catalogue**: search left, undo and redo right; categories as tabs; tiles in one scrolling row (picture 96 × 84, name, price; red when too expensive).
- **In hand / chosen**: name and price or the reason why it cannot stand there, in the middle; buttons; colours.
- **Colours**: the parts of the thing as pills with a colour dot, under them one scrolling row: pipette, copied colours, shades of the present one, the palette, any colour. `i.sep` is a thin divider.
- **Building**: hint left, undo and redo right; ten tools (icon, name, price); under them what belongs to the tool in hand: floors and walls (tabs, "Egész szoba" at the right end, tiles 84 px, colours), doors and windows (tiles, colours), storeys, roof. Without a tool: value of the house. With a tool the tool buttons are lower and without price (`tools slim`).

What is drawn in the house itself (furniture in hand with its plate and arrow, helper shapes while drawing) is in `GameSession.GhostView` and `GameSession.Marks`.

## Character editor (`Editor`)

PC: at the left, 440 px, full height; the figure stands in the free part (`Studio.InsetLeft`/`InsetBottom`; the view calls `Editor.Inset()` when sizes change). Lying phone: left, `min(430, 54%)`, tabs in one scrolling row. Narrow: sheet at the bottom, 54% high.
Header with cancel and done; 17 tabs (wrap to several lines on PC); two switches for looking without clothes (in underwear) and without hair; the page. Dragging beside the panel turns the figure, on the body it shapes the chosen part (`Studio`), wheel or two fingers zoom.
