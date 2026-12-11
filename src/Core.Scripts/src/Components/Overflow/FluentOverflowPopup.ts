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
 * When `trigger-mode="manual"`, Blazor cancels the native toggle of the trigger click,
 * and the popup is only opened or closed by `showPopup`, `hidePopup` or `togglePopup`.
 * The trigger keeps its `popovertarget` so that clicking it does not light-dismiss an opened popup.
 *
 * @fires overflowchange - Reports the current overflow state.
 * @fires fluentoverflowchange - Fluent-prefixed alias of `overflowchange` with the same detail.
 * @fires fluentpopovertoggle - Reports the `oldState` and `newState` of the popup, when it is opened or closed.
 *
 * @slot - Items managed by the overflow controller.
 * @slot trigger - Button toggling the popup. A `[target="count"]` descendant receives the hidden count.
 * @slot menu - Popup element. A `[target="content"]` list receives one `<li>` per hidden item.
 */

import { template } from './FluentOverflowTemplate';
import { Microsoft as OverflowControllerFile } from './FluentOverflowController';
import { StartedMode } from '../../d-ts/StartedMode';
import type { OverflowChangeDetail } from './FluentOverflowTypes';

export namespace Microsoft.FluentUI.Blazor.Components.OverflowPopup {

  import OverflowController = OverflowControllerFile.FluentUI.Blazor.Components.Overflow.OverflowController;

  /** Registers the `fluent-overflow-popup` custom element. */
  export function registerComponent(blazor: Blazor, mode: StartedMode): void {
    if (!customElements.get('fluent-overflow-popup')) {
      customElements.define('fluent-overflow-popup', OverflowPopup);
    }
  }

  /** Opens the popup of the `fluent-overflow-popup` element identified by `id`, when items overflow. */
  export function showPopup(id: string): void {
    getOverflowPopup(id)?.togglePopup(true);
  }

  /** Closes the popup of the `fluent-overflow-popup` element identified by `id`. */
  export function hidePopup(id: string): void {
    getOverflowPopup(id)?.togglePopup(false);
  }

  /** Opens or closes the popup of the `fluent-overflow-popup` element identified by `id`, depending on its current state. */
  export function togglePopup(id: string): void {
    getOverflowPopup(id)?.togglePopup();
  }

  /** Returns the latest browser measurement without requiring continuous Blazor synchronization. */
  export function getOverflowState(id: string): OverflowChangeDetail {
    const host = getOverflowPopup(id);
    if (!host?.isConnected) {
      throw new Error(`The overflow popup '${id}' is not connected.`);
    }
    return host.getOverflowState();
  }

  function getOverflowPopup(id: string): OverflowPopup | undefined {
    const element = document.getElementById(id);
    return element instanceof OverflowPopup ? element : undefined;
  }

  /** Custom element that lists the items hidden by `OverflowController` in a popup. */
  class OverflowPopup extends HTMLElement {
    static readonly observedAttributes = [
      'orientation', 'selector', 'pre-overflow-count', 'trigger-label', 'overflow-sync',
    ];

    private controller?: OverflowController;
    private hoverCloseTimeout?: number;
    private announcementTimeout?: number;
    private overflowCount?: number;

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
      this.trigger?.setAttribute('aria-expanded', String(this.popup?.matches(':popover-open') ?? false));

      // The `toggle` event of the popover does not bubble: listen during the capture phase.
      this.addEventListener('toggle', this.handlePopupToggle, { capture: true });
      this.addEventListener('mouseenter', this.handleTriggerHover, { capture: true });
      this.addEventListener('mouseleave', this.handleTriggerHover, { capture: true });

      // Getters are read at each layout, so attribute changes are always taken into account.
      this.controller = new OverflowController({
        host,
        batchLayout: true,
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
        shouldNotifyBlazor: () => this.getAttribute('overflow-sync') !== 'false',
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
      this.overflowCount = undefined;
      this.controller?.disconnect();
      this.controller = undefined;
    }

    /** Requests a new layout after an observed attribute changes. */
    attributeChangedCallback(): void {
      this.controller?.requestRefresh();
    }

    /** Returns the latest measured state when the developer explicitly refreshes a context. */
    getOverflowState(): OverflowChangeDetail {
      if (!this.controller) {
        throw new Error(`The overflow popup '${this.id}' has no active controller.`);
      }
      if (this.overflowCount === undefined) {
        this.controller.refresh();
      }
      return this.controller.getOverflowState();
    }

    /**
     * Opens (`force` is `true`), closes (`force` is `false`) or toggles (`force` is `undefined`) the popup.
     * The popup is not opened while no item overflows, because the trigger it is anchored to is hidden.
     */
    togglePopup(force?: boolean): void {
      const popup = this.popup;
      if (!popup) {
        return;
      }

      const opened = popup.matches(':popover-open');
      const open = force ?? !opened;
      if (open === opened || (open && (this.overflowCount ?? this.getOverflowState().overflowCount) === 0)) {
        return;
      }

      popup.togglePopover(open);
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

      // Every change of the hidden count (items added or removed, resizing) is announced, but not the initial layout.
      if (this.overflowCount !== undefined && this.overflowCount !== overflowCount) {
        this.announce(this.getAttribute('status-label')?.replace('{0}', count));
      }
      this.overflowCount = overflowCount;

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

    /** Reflects the popup state on the trigger, for assistive technologies, and reports it to Blazor. */
    private readonly handlePopupToggle = (event: Event): void => {
      if (event.target === this.popup) {
        const toggle = event as ToggleEvent;
        const opened = toggle.newState === 'open';
        this.trigger?.setAttribute('aria-expanded', String(opened));
        if (!opened) {
          this.cancelHoverClose();
        }

        // In mouseover mode, screen readers only announce the hidden count (accessible name of the trigger).
        if (opened && this.getAttribute('trigger-mode') !== 'mouseover') {
          this.announce(this.hiddenItemsText);
        }

        // The native `toggle` event does not bubble: Blazor receives this event (`@onpopovertoggle`) from the host.
        this.dispatchEvent(new CustomEvent('fluentpopovertoggle', {
          detail: { oldState: toggle.oldState, newState: toggle.newState },
          bubbles: true,
          composed: true,
        }));
      }
    };
  }
}
