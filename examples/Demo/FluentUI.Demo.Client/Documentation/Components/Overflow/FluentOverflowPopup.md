---
title: Overflow Popup
route: /OverflowPopup
icon: MoreHorizontal
---

# Overflow Popup

The `FluentOverflowPopup<TItem>` component displays as many items as the available space allows.
The hidden items are listed in a popup that the user opens or closes by clicking (or tapping) the overflow button by default.

The default click interaction does not require hovering, making it suitable for touch devices and keyboard users.
The component provides the accessible button and popup, while templates let you customize their content.

The component is based on the `fluent-overflow-popup` web component and on the native HTML
[Popover API](https://developer.mozilla.org/docs/Web/API/Popover_API): the overflow is measured,
and the popup is opened or closed, by the browser. The component therefore also works with static
server-side rendering (SSR), without any interactive render mode.

## Simple usage

Resize the container to hide some items, then click the `+N` badge to display the hidden items.
Click the badge again, press **Escape**, or click outside the popup to close it.

{{ OverflowPopupDefault }}

## Overflow not visible on load

Set `VisibleOnLoad="false"` to hide the items until the component has measured the available space,
preventing a flickering effect. Resize the container so some items overflow, then refresh the page
to compare this example with the one above.

{{ OverflowPopupVisibleOnLoad }}

## Mouse-over mode

Set `TriggerMode="OverflowTriggerMode.MouseOver"` to open the popup when the mouse enters the overflow button
like a tooltip. A short closing delay lets the user cross the gap between the button and the popup.
Entering either cancels the pending closure. It closes when the pointer leaves both the button and the popup,
including when the user leaves the button without entering the popup, when **Escape** is pressed,
or when the user clicks outside it. No interactive render mode is required.

Hover over the `+N` badge to display the hidden items.

{{ OverflowPopupTooltipExample }}

Clicking, tapping, and keyboard activation remain available in both modes.
Use the default `OverflowTriggerMode.Click` when opening the popup should require an explicit action.

## Data-bound items

Supply `Items` to render source objects through `ItemTemplate`, whose context is `TItem`.
Each invocation must produce exactly one root HTML element.
When `Items` is supplied, `ChildContent` and `Selector` are not used.

`MaxRenderedItems="20"` renders only the first 20 source items for browser measurement.
All remaining source items are always hidden.
This example supplies 100 `ResourceUrl` objects and renders only the first 10 hidden objects
through `overflow.Items.Take(10)` in a custom template.

{{ OverflowPopupItemsExample }}

Without an `OverflowTemplate`, the popup lists the text content of the hidden rendered items,
followed by the `ItemText` of the items that are not rendered (defaults to the string representation of each item).

## Custom templates

`MoreTemplate` customizes the content of the overflow button, and `OverflowTemplate` the content of the popup.
Both receive an `OverflowContext<TItem>`. The button and the popup themselves remain managed by the component,
so keyboard support, ARIA attributes and positioning are preserved.

The custom button content includes a descriptive accessible name, and the hidden
labels are rendered as a named list inside the popup.

{{ OverflowPopupCustomExample }}

> [!NOTE]
> The `MoreTemplate` content is rendered inside a native `<button>`: do not add interactive elements (buttons, links).
> This content becomes the accessible name of the button: if it only contains an icon or a count such as `+3`,
> add descriptive, visually hidden text.

## Dynamic items

Use the add/remove actions to change the items and observe automatic overflow recalculation.
The component manages the button and popup; no additional button, separate popover, or `Opened` state is required.

{{ OverflowPopupDynamicItemsExample }}

## Selector-based overflow

Set `Selector=".overflow-item"` so only matching direct children are managed.
The items with `behavior="fixed"` remain visible as the container is resized.

{{ OverflowPopupSelectorExample }}

## Multiple items with ellipsis behavior

Use the `Selector` parameter to choose the managed direct children,
and the `behavior` attribute on direct children to keep an item visible:
`behavior="fixed"` keeps the item at full size, and `behavior="ellipsis"` lets it shrink with a text ellipsis.

This example combines multiple items with ellipsis behavior and normal overflowed items.

{{ OverflowPopupMultipleFixedItemsExample }}

## Accessibility

The default `TriggerMode="OverflowTriggerMode.Click"` is the accessible mode (WCAG 2.2 AA, keyboard, Narrator and NVDA).

- The overflow button is a native `<button>`: it is reachable with **Tab** and activated with **Enter** or **Space**.
- The `aria-expanded` attribute of the button reflects the popup state.
- With the default `MoreTemplate`, the accessible name of the button contains the number of hidden items (e.g. *3 hidden items*).
  This text can be translated using the `OverflowPopup_MoreButtonLabel` resource.
- The default popup content is a list, named by the button. The popup follows the button in the DOM,
  so screen readers read it right after the button, and **Tab** moves to its interactive content.
- In `Click` mode, opening the default popup announces the hidden items through a polite live region.
- **Escape**, or a click outside the popup, closes it.
- In `MouseOver` mode, the popup remains reachable after leaving the button, and moving between its
  child elements does not dismiss it. Leaving both the button and the popup closes it after a short delay; **Escape** dismisses it without
  moving the pointer, supporting the hover-content requirements of WCAG 1.4.13.
  Screen readers only announce the number of hidden items (accessible name of the button), not the list.
- A polite live region announces the number of hidden items when items are added or removed,
  but not on the initial load or when the available space changes. It uses the `OverflowPopup_MoreButtonLabel` resource.
- When `MoreTemplate` or `OverflowTemplate` is customized, the accessibility of this content is your responsibility:
  the component no longer sets the button's accessible name (`MoreTemplate`) or announces the popup content (`OverflowTemplate`).
  The native button, `aria-expanded`, the keyboard support and the hidden count announcements are preserved.

## Static server-side rendering

- The measurement, the count displayed by the default button, the default popup content, and the live region announcements are managed by the web component.
- `MoreTemplate` and `OverflowTemplate` are rendered by Blazor. Without an interactive render mode, their `OverflowContext`
  does not contain the measured items. In `MoreTemplate`, add an element with the `target="count"` attribute
  to display the count computed by the web component (e.g. `<span target="count"></span>`).
- `OnMoreClick` and `OnOverflowRaised` require an interactive render mode.

## API FluentOverflowPopup

{{ API Type=FluentOverflowPopup }}

## Changes since version 5.2.0

Version 5.2.0 replaces the previous implementation. The following changes apply when migrating from earlier versions:

| Area | Before version 5.2.0 | Since version 5.2.0 |
| --- | --- | --- |
| Default interaction | Hidden items appeared in a tooltip on hover. | A native popup opens on click, tap, or keyboard activation. Use `TriggerMode="OverflowTriggerMode.MouseOver"` for hover opening; click and keyboard activation remain available. |
| Overflow button | Custom `MoreTemplate` content had to provide its own interaction. | The component always provides a native `<button>`. `MoreTemplate` customizes only its content: remove nested buttons or links and provide a descriptive accessible name. |
| Overflow content | `OverflowTemplate` was rendered separately; custom popovers needed their own opening state. | `OverflowTemplate` is rendered inside the managed popup. Remove external tooltip or popover wrappers and their opening state. |
| Click callback | `OnMoreClick` applied only to the default trigger. | `OnMoreClick` is also invoked with a custom `MoreTemplate`. The browser toggles the popup independently of the callback; do not use it to manage opening state. |
| Keyboard and accessibility | Trigger semantics and keyboard handling depended on the chosen template. | The native button supports **Tab**, **Enter**, and **Space**, with synchronized `aria-expanded`. The default popup is a named list; **Escape** and outside clicks dismiss it. |
| Default item text | `ItemText` supplied the tooltip text for all data-bound hidden items. | Rendered hidden items use their DOM text content. `ItemText` applies only to source items omitted by `MaxRenderedItems`; use `OverflowTemplate` to customize all hidden items. |
| Legacy APIs | `UseTooltipService`, `RefreshAsync()` and `OverflowRaisedAsync(...)` were available. | These APIs are no longer exposed. The popup uses the native Popover API, and overflow recalculation and state synchronization are automatic. |

The default count and popup content are updated in the browser, including in static SSR.
Measured template contexts and the `OnMoreClick` and `OnOverflowRaised` callbacks still require an interactive render mode.

The data-binding and layout model is preserved: `Items`, `ItemTemplate`, `MaxRenderedItems`, `Selector`,
`Orientation`, `VisibleOnLoad`, and the `fixed` and `ellipsis` behaviors remain supported.
Both templates still receive an `OverflowContext<TItem>`, including typed hidden items and the overflow button identifier.
