/**
 * Defines the `OverflowPopup` class and the Web Component behavior.
 *
 * `<fluent-overflow-popup>` displays as many direct children as available space allows,
 * and lists the hidden items in a popup that the user opens or closes by clicking the trigger,
 * or hovering over it when `trigger-mode="mouseover"`.
 *
 * The popup uses the native Popover API: the trigger is a `<button popovertarget="...">`
 * and the popup a `[popover]` element. The browser handles opening and closing
 * (click, Enter, Space, Escape, click outside), even without an interactive render mode.
 *
 * @fires overflowchange - Reports the current overflow state.
 * @fires fluentoverflowchange - Fluent-prefixed alias of `overflowchange` with the same detail.
 *
 * @slot - Items managed by the overflow controller.
 * @slot trigger - Button toggling the popup. A `[target="count"]` descendant receives the hidden count.
 * @slot menu - Popup element. A `[target="content"]` list receives one `<li>` per hidden item.
 */

import { template } from './FluentOverflowTemplate';
import { Microsoft as OverflowControllerFile } from './FluentOverflowController';
import { StartedMode } from '../../d-ts/StartedMode';

export namespace Microsoft.FluentUI.Blazor.Components.OverflowPopup {

  import OverflowController = OverflowControllerFile.FluentUI.Blazor.Components.Overflow.OverflowController;

  /** Registers the `fluent-overflow-popup` custom element. */
  export function registerComponent(blazor: Blazor, mode: StartedMode): void {
    if (!customElements.get('fluent-overflow-popup')) {
      customElements.define('fluent-overflow-popup', OverflowPopup);
    }
  }

  /** Custom element that lists the items hidden by `OverflowController` in a popup. */
  class OverflowPopup extends HTMLElement {
    static readonly observedAttributes = ['orientation', 'selector', 'pre-overflow-count', 'trigger-label'];

    private controller?: OverflowController;
    private hoverCloseTimeout?: number;
    private announcementTimeout?: number;
    private itemsCount?: number;

    /** Creates the shadow DOM shared with `fluent-overflow`. */
    constructor() {
      super();
      this.attachShadow({ mode: 'open' }).append(template.content.cloneNode(true));
    }

    /** Button toggling the popup. */
    private get trigger(): HTMLElement | null {
      return this.querySelector(':scope > [slot="trigger"]');
    }

    /** Popover listing the hidden items. */
    private get popup(): HTMLElement | null {
      return this.querySelector(':scope > [slot="menu"]');
    }

    /** Text of the hidden items listed by the default popup content, or `undefined` when this content is customized. */
    private get hiddenItemsText(): string | undefined {
      const content = this.popup?.querySelector('[target="content"]');
      return content ? Array.from(content.children, (entry) => entry.textContent?.trim()).join(', ') : undefined;
    }

    /** Starts overflow management when the element enters the document. */
    connectedCallback(): void {
      const host = this;
      const shadow = this.shadowRoot!;
      const triggerSlot = shadow.querySelector<HTMLSlotElement>('slot[name="trigger"]')!;

      // The `toggle` event of the popover does not bubble: listen during the capture phase.
      this.addEventListener('toggle', this.handlePopupToggle, { capture: true });
      this.addEventListener('mouseenter', this.handleTriggerHover, { capture: true });
      this.addEventListener('mouseleave', this.handleTriggerHover, { capture: true });

      // Getters are read at each layout, so attribute changes are always taken into account.
      this.controller = new OverflowController({
        host,
        threshold: 0,
        maxRenderedItems: Number.POSITIVE_INFINITY,
        layoutContainer: shadow.querySelector<HTMLElement>('[part="container"]')!,
        gapContainer: shadow.querySelector<HTMLElement>('[part="items"]')!,
        get querySelector() { return host.getAttribute('selector') ?? ''; },
        get preOverflowCount() { return Number(host.getAttribute('pre-overflow-count')) || 0; },
        get visibleOnLoad() { return host.getAttribute('visible-on-load') !== 'false'; },
        // Slotted children (trigger and popup) are not managed items.
        get layoutChildren() { return Array.from(host.children).filter((child): child is HTMLElement => child instanceof HTMLElement && !child.slot); },
        get reservedElement() { return host.trigger ?? undefined; },
        setOverflowActive: (active) => { triggerSlot.hidden = !active; },
        onLayoutChanged: (detail, hiddenItems) => this.updatePresentation(detail.overflowCount, hiddenItems),
      });
      this.controller.connect();
    }

    /** Stops overflow management when the element leaves the document. */
    disconnectedCallback(): void {
      this.removeEventListener('toggle', this.handlePopupToggle, { capture: true });
      this.removeEventListener('mouseenter', this.handleTriggerHover, { capture: true });
      this.removeEventListener('mouseleave', this.handleTriggerHover, { capture: true });
      this.cancelHoverClose();
      window.clearTimeout(this.announcementTimeout);
      this.itemsCount = undefined;
      this.controller?.disconnect();
      this.controller = undefined;
    }

    /** Requests a new layout after an observed attribute changes. */
    attributeChangedCallback(): void {
      this.controller?.requestRefresh();
    }

    /** Synchronizes the trigger and the popup with the hidden items. */
    private updatePresentation(overflowCount: number, hiddenItems: readonly Element[]): void {
      const count = String(overflowCount);
      const trigger = this.trigger;
      const popup = this.popup;

      // The controller observes the whole subtree: the DOM is only updated when a value changes, to avoid endless refreshes.
      const countTarget = trigger?.querySelector('[target="count"]');
      if (countTarget && countTarget.textContent !== count) {
        countTarget.textContent = count;
      }

      // Accessible name of the trigger: `{0}` is replaced by the hidden count (e.g. "{0} hidden items").
      const label = this.getAttribute('trigger-label')?.replace('{0}', count);
      if (trigger && label && trigger.getAttribute('aria-label') !== label) {
        trigger.setAttribute('aria-label', label);
      }

      // Default content: one `<li overflow-entry>` per hidden item, placed before the `<li>`
      // rendered by Blazor (items never rendered for measurement), which are left untouched.
      const content = popup?.querySelector('[target="content"]');
      const entries = content?.querySelectorAll(':scope > [overflow-entry]') ?? [];
      const texts = hiddenItems.map((item) => item.textContent?.trim() ?? '');
      if (content && texts.join('\n') !== Array.from(entries, (entry) => entry.textContent).join('\n')) {
        entries.forEach((entry) => entry.remove());
        content.prepend(...texts.map((text) => {
          const entry = document.createElement('li');
          entry.setAttribute('overflow-entry', '');
          entry.textContent = text;
          return entry;
        }));
      }

      // Only content changes (items added or removed) are announced: not the initial layout or resizing.
      const itemsCount = (this.controller?.getManagedItems().length ?? 0) + (Number(this.getAttribute('pre-overflow-count')) || 0);
      if (this.itemsCount !== undefined && this.itemsCount !== itemsCount) {
        this.announce(this.getAttribute('status-label')?.replace('{0}', count));
      }
      this.itemsCount = itemsCount;

      // The trigger is hidden when nothing overflows: close its popup.
      if (overflowCount === 0) {
        popup?.togglePopover(false);
      }
    }

    /** Announces a message to screen readers through the `[overflow-status]` live region rendered after the host. */
    private announce(message: string | undefined): void {
      const status = this.nextElementSibling;
      if (!message || !status?.hasAttribute('overflow-status')) {
        return;
      }

      // Clearing first, then delaying the message, lets screen readers announce an identical message again,
      // after the state of the trigger (e.g. "expanded").
      window.clearTimeout(this.announcementTimeout);
      status.textContent = '';
      this.announcementTimeout = window.setTimeout(() => status.textContent = message, 100);
    }

    /** Keeps the popup open while the pointer travels from the trigger to its content. */
    private readonly handleTriggerHover = (event: Event): void => {
      if (this.getAttribute('trigger-mode') !== 'mouseover') {
        return;
      }

      const trigger = this.trigger;
      const popup = this.popup;
      if (event.target !== trigger && event.target !== popup) {
        return;
      }

      this.cancelHoverClose();
      if (event.type === 'mouseenter') {
        if (event.target === trigger) {
          popup?.togglePopover(true);
        }
      } else {
        // Allow the pointer to cross the gap between the button and the popup.
        this.hoverCloseTimeout = window.setTimeout(() => {
          this.hoverCloseTimeout = undefined;
          const popup = this.popup;
          // The popup stays open while it contains the focus (e.g. a link of a custom OverflowTemplate),
          // so the focused element is not hidden: Escape or a click outside still closes it.
          if (this.getAttribute('trigger-mode') === 'mouseover'
            && !this.trigger?.matches(':hover') && !popup?.matches(':hover, :focus-within')) {
            popup?.togglePopover(false);
          }
        }, 200);
      }
    };

    private cancelHoverClose(): void {
      window.clearTimeout(this.hoverCloseTimeout);
      this.hoverCloseTimeout = undefined;
    }

    /** Reflects the popup state on the trigger, for assistive technologies. */
    private readonly handlePopupToggle = (event: Event): void => {
      if (event.target === this.popup) {
        const opened = (event as ToggleEvent).newState === 'open';
        this.trigger?.setAttribute('aria-expanded', String(opened));
        if (!opened) {
          this.cancelHoverClose();
        }

        // In mouseover mode, screen readers only announce the hidden count (accessible name of the trigger).
        if (opened && this.getAttribute('trigger-mode') !== 'mouseover') {
          this.announce(this.hiddenItemsText);
        }
      }
    };
  }
}
