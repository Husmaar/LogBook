---
name: "logbook-design"
description: "Use when designing or building any screen, form, list, modal or admin page for Logbogen (the Danish kayak/rowing club logbook app) so it matches the existing red/teal look."
---

# LogBook design

Logbogen is a Danish rowing/kayak club logbook. The look is flat, blocky and
high-contrast: solid red bars, light-grey panels, teal for positive actions, no rounded corners,
no shadows except on modals, no gradients, no emoji.

## Colors

| Token | Hex | Use |
|---|---|---|
| red-dark | `#8b0d0d` | Section headers ("ADMINISTRATION", "VÆLG BÅD"), member-number accents, link color |
| red | `#a41515` | Menu items, menu column fill, page-title text, title underline, primary red button (Næste, Slet) |
| red-active | `#7F1313` | Active/selected menu item |
| red-darker | `#5c0808` | Column-header labels, field labels, link hover |
| red-border | `#b51c1c` | 1px divider between menu items |
| red-badge | `#be1d1d` | Reserved for trip-indicator badges only (see below) |
| teal | `#1f6b56` | Gem/save, Nyt medlem, Rediger, confirm actions, focus outline |
| grey-panel | `#e6e9ef` | List rows, form panels, search field |
| grey-hover | `#dde1ea` | Row hover |
| grey-light | `#eef0f4` | Modal background |
| grey-input-ro | `#f4f5f8` | Read-only input |
| pink | `#f2cfcf` | Selected sub-row / search row (from original app) |
| border | `#c9ced8` | Input borders |
| text | `#1c1c1c` | Body text, outline buttons |
| text-muted | `#444a55` / `#5c6170` | Secondary text, meta lines |
| white | `#ffffff` | Page background |

## Typography

- Headings, menu items, buttons, labels: **futura_mdcn_btmedium** (inculded in the wwwroot folder), weight 500, `text-transform: uppercase`.
  - Section header 20px · page title 22px · menu item 17px · button 15–16px · field/column label 13px with `letter-spacing: 0.3px`.
- Body: **Lucida Sans**, 14–16px, weight 400 (600 for names/emphasis).
- Member numbers in lists: Futura 18px, red-dark.

## Page shell

- Outer wrapper: white, `padding: 8px`, `display: flex; flex-wrap: wrap; gap: 8px`, `min-height` = frame height (820px at 1280 wide) so the margin is 8px on all four sides.
- **Left menu column**: `width: 292px`, background red, flex column.
  - Top: 48px tall header bar in red-dark, futura 20px uppercase, `padding: 0 20px`, `border-bottom: 1px solid #a01212`.
  - Items: red background, futura 17px uppercase white, `padding: 8px 20px`, `border-bottom: 1px solid #b51c1c` — including the last item.
  - Active item: background red-active, white text, `aria-current="page"`.
  - Admin menu entries: Bådliste, Bådtype, Sværhedsgrader, Medlemmer, Destination, Reservation. No sub-items, no "back" link — list/create/import actions live in the content area.
- **Content column**: `flex: 999 1 560px; min-width: 0; display: flex; flex-direction: column; gap: 6px`.
  - **Title row**: white, `min-height: 48px` (same as the menu header so the rule lines up with its bottom edge), `padding: 0 16px`, `border-bottom: 3px solid #a41515`. Title in futura 22px uppercase red. No breadcrumb on create and edit pages; delete and import pages have one before the title in futura 14px uppercase text-muted with a `/` separator. Search and action buttons sit inside the band at 36px height.

## Components

**List (overview)**
- Column labels: futura 13px uppercase red-darker, same grid as rows, `padding: 8px 16px 2px`.
- Rows: grey-panel, `min-height: 56px`, `padding: 0 16px`, `gap: 6px` between rows, CSS grid with fixed widths for number and action columns (e.g. `110px 1.4fr 1.6fr 104px`). Hover grey-hover. The row container is `flex: 1 1 auto` so pagination sticks to the bottom.
- Keep lists lean: id, name and the one or two most identifying fields. Dates, licence numbers etc. belong in details.
- Row actions, right-aligned, 44×44: Vis (white square, teal eye icon) and Rediger (teal square, white pencil). No delete in lists.
- Title row actions: Importér (outline button) and Nyt medlem (teal with + icon). No record count in the title.
- Pagination: "Viser 1–8 af 25" left; Forrige (outline) and Næste (red) right, 36px. Boat categories, boat types and difficulties are short lists: no search and no pagination.

**Forms (create / edit are identical full-page forms)**
- Panel: grey-panel, `padding: 28px 32px`, `flex: 1 1 auto`, two-column grid `repeat(2, minmax(0,1fr))`, `gap: 18px 28px`; textarea spans full width.
- Labels above fields: futura 13px uppercase red-darker; required marked with ` *`.
- Inputs: 40px tall, 1px border `#c9ced8`, white, Source Sans 15px. Read-only/system fields (e.g. Medlemsnr) use grey-input-ro with a 12px muted helper line. Focus: `outline: 2px solid teal`.
- Meta line ("Sidst ændret … af …") in 12px muted above the buttons.
- Button row: **Slet** (red, filled, × icon) on the far left on edit forms only; **Cancel** (outline) then **Gem** (teal, filled) pushed to the right, so Gem is always the rightmost button. Buttons 44px tall, futura 16px uppercase, `padding: 0 28px`.

**Buttons**
- Primary positive: teal fill, white text.
- Primary destructive / navigation: red fill, white text.
- Secondary (Cancel, Luk, Forrige, Importér): transparent fill, `1px solid #1c1c1c`, text `#1c1c1c`.
- Icon-only: 44×44 square, `aria-label`. Icons are inline stroke SVGs (2–3px stroke, round caps), never emoji or icon fonts.
- Minimum touch target 44px; title-row buttons may be 36px.

**Modals (details, confirmations)**
- Backdrop `rgba(60,20,20,0.35–0.45)`; the page behind may be blurred 2px at 55% opacity in mockups.
- Dialog: grey-light, `max-width: 460–560px`, `padding: 24px`, `box-shadow: 0 12px 40px rgba(0,0,0,0.35)`, no radius.
- Title: futura 22px uppercase red; one-line subtitle in 14px red-darker. Close × top-right (44×44, black). No number badges in modal headers.
- Details modal: two-column label/value grid, labels futura 13px uppercase red-darker, values 16px (names 600). Buttons: Rediger (teal) + Luk (outline).
- Confirm-delete popup: title "Slet medlem?", plain-language consequence text, **Ja, slet** (red) + **Cancel** (outline). Delete is only reachable from the edit page's Slet button, never from a list.

## Layout rules

- Everything is left-aligned to a 16px inner gutter in the content column and 20px in the menu.
- Horizontal rules must align with something: the title underline aligns with the menu header's bottom edge; row edges align with the title row edges.
- Pages are fluid (`expand: fill`): the menu stacks above content on narrow screens, toolbars wrap, wide tables scroll in an `overflow-x: auto` box.
- Use real `<button>`, `<a href>`, `<input>` + `<label>` even in mockups.
