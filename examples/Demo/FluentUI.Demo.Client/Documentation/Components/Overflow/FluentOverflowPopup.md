---
title: Overflow Popup
route: /OverflowPopup
icon: MoreHorizontal
---

# Overflow Popup

The `FluentOverflowPopup<TItem>` component displays as many items as the available space allows.
The hidden items are listed in a popup that the user opens or closes by clicking (or tapping) the overflow button by default.

Unlike the [FluentOverflow](/Overflow) component, which displays the hidden items in a tooltip,
this component does not require hovering, making it suitable for touch devices and keyboard users.

The examples below use the same items, data sources, selectors and overflow behaviors as the
corresponding [FluentOverflow examples](/Overflow). For simple examples, only the component name changes.
Custom examples retain the same data and event handlers, with small template adaptations because
`FluentOverflowPopup` already provides the accessible button and popup.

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
All remaining source items are always hidden. As in the `FluentOverflow` data-bound example,
this example supplies 100 `ResourceUrl` objects and renders only the first 10 hidden objects
through `overflow.Items.Take(10)` in a custom template.

{{ OverflowPopupItemsExample }}

Without an `OverflowTemplate`, the popup lists the text content of the hidden rendered items,
followed by the `ItemText` of the items that are not rendered (defaults to the string representation of each item).

## Custom templates

`MoreTemplate` customizes the content of the overflow button, and `OverflowTemplate` the content of the popup.
Both receive an `OverflowContext<TItem>`. The button and the popup themselves remain managed by the component,
so keyboard support, ARIA attributes and positioning are preserved.

This example mirrors `OverflowCustomExample`: the same labels, catalog, add/remove actions and
`OnOverflowRaised` handler are used. `TriggerMode="OverflowTriggerMode.MouseOver"` preserves the
hover behavior. The custom button content includes a descriptive accessible name, and the hidden
labels are rendered as a named list instead of being wrapped in a separate `FluentTooltip`.

{{ OverflowPopupCustomExample }}

> [!NOTE]
> The `MoreTemplate` content is rendered inside a native `<button>`: do not add interactive elements (buttons, links).
> This content becomes the accessible name of the button: if it only contains an icon or a count such as `+3`,
> add descriptive, visually hidden text.

## Dynamic items

This example mirrors `OverflowCustomPopupExample` with the same items and add/remove actions.
Unlike with `FluentOverflow`, no nested `FluentButton`, separate `FluentPopover`, or `Opened` state
is required: the button and popup are managed by the component.

{{ OverflowPopupDynamicItemsExample }}

## Selector-based overflow

Set `Selector=".overflow-item"` so only matching direct children are managed.
The items with `behavior="fixed"` remain visible as the container is resized.

{{ OverflowPopupSelectorExample }}

## Multiple items with ellipsis behavior

As with `FluentOverflow`, use the `Selector` parameter to choose the managed direct children,
and the `behavior` attribute on direct children to keep an item visible:
`behavior="fixed"` keeps the item at full size, and `behavior="ellipsis"` lets it shrink with a text ellipsis.

This example combines multiple items with ellipsis behavior and normal overflowed items.

{{ OverflowPopupMultipleFixedItemsExample }}

## Accessibility

- The overflow button is a native `<button>`: it is reachable with **Tab** and activated with **Enter** or **Space**.
- The `aria-expanded` attribute of the button reflects the popup state.
- With the default `MoreTemplate`, the accessible name of the button contains the number of hidden items (e.g. *3 hidden items*).
  This text can be translated using the `OverflowPopup_MoreButtonLabel` resource.
- The default popup content is a list, named by the button. The popup follows the button in the DOM,
  so screen readers read it right after the button, and **Tab** moves to its interactive content.
- **Escape**, or a click outside the popup, closes it.
- In `MouseOver` mode, the popup remains reachable after leaving the button, and moving between its
  child elements does not dismiss it. Leaving both the button and the popup closes it after a short delay; **Escape** dismisses it without
  moving the pointer, supporting the hover-content requirements of WCAG 1.4.13.
- In interactive render modes, a polite live region announces the number of hidden items when it changes.

## Static server-side rendering

- The measurement, the count displayed by the default button, and the default popup content are managed by the web component.
- `MoreTemplate` and `OverflowTemplate` are rendered by Blazor. Without an interactive render mode, their `OverflowContext`
  does not contain the measured items. In `MoreTemplate`, add an element with the `target="count"` attribute
  to display the count computed by the web component (e.g. `<span target="count"></span>`).
- `OnMoreClick` and `OnOverflowRaised` require an interactive render mode.

## API FluentOverflowPopup

{{ API Type=FluentOverflowPopup }}
