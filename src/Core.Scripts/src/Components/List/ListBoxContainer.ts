import * as FluentUIComponents from '@fluentui/web-components'
import { Updates } from '@microsoft/fast-element';

/**
 * ListBoxContainer - Enhances FluentUI Listbox with keyboard navigation and multi-select support.
 * 
 * The `Init` function initializes a `ListBoxContainer` by attaching a `ListboxExtended` instance to a `fluent-listbox` element.
 * Call this from Blazor via JS interop after the component renders: 
 *   await jsModule.InvokeVoidAsync("Microsoft.FluentUI.Blazor.Components.ListBoxContainer.initialize", "container-id");
 * 
 * The ListboxExtended class provides:
 * - Keyboard navigation (ArrowUp/Down to navigate, Space/Enter to select)
 * - Multi-select mode support (controlled by 'multiple' attribute on container)
 * - Tab index management for accessibility
 * - Automatic synchronization of rendered selection state via MutationObserver
 * - Custom 'listboxchange' event dispatched for user selections (detail.selectedOptions contains semicolon-separated IDs)
 * 
 * Usage: Place a 'multiple' attribute on the container div to enable multi-select mode. 
 * Each fluent-option must have an 'id' attribute for tracking selections.
 */
export namespace Microsoft.FluentUI.Blazor.Components.ListBoxContainer {
  const instances = new WeakMap<FluentUIComponents.Listbox, ListboxExtended>();

  export async function initialize(id: string): Promise<void> {
    const container = document.getElementById(id) as HTMLElement;
    const listbox = container?.querySelector('fluent-listbox') as FluentUIComponents.Listbox;
    if (!listbox) {
      throw new Error(`Unable to initialize listbox '${id}': element not found.`);
    }

    let instance = instances.get(listbox);
    if (!instance) {
      instance = new ListboxExtended(listbox, container);
      instances.set(listbox, instance);
    }

    await instance.ready;
    await Updates.next();
    instance.refresh();
  }

  export async function ensureReady(id: string): Promise<void> {
    await initialize(id);
  }

  export function refresh(id: string) {
    const container = document.getElementById(id) as HTMLElement;
    const listbox = container?.querySelector('fluent-listbox') as FluentUIComponents.Listbox;
    if (listbox) {
      const instance = instances.get(listbox);
      if (!instance) {
        throw new Error(`Unable to refresh listbox '${id}': listbox is not initialized.`);
      }
      instance.refresh();
    }
  }

  /**
   * Extends the FluentUI Listbox component with additional functionality.
   */
  class ListboxExtended {

    public readonly ready: Promise<void>;
    private isInitialized: boolean = false;
    private container: HTMLElement;
    private listbox: FluentUIComponents.Listbox;
    private lastSelectedOptions: string = '';

    /**
     * Initializes a new instance of the ListboxExtended class.
     * @param element The FluentUI Listbox element.
     */
    constructor(element: FluentUIComponents.Listbox, container: HTMLElement) {
      this.container = container;
      this.listbox = element;
      this.listbox.addEventListener("keydown", this.keydownHandler);
      this.container.addEventListener("click", this.raiseSelectedOptionsChangeEvent);

      this.ready = this.initializeAsync();

    }

    private async initializeAsync(): Promise<void> {
      await Promise.all([
        customElements.whenDefined('fluent-listbox'),
        customElements.whenDefined('fluent-option')
      ]);
      await Updates.next();
      this.refresh(true);
      await Updates.next();
      this.lastSelectedOptions = this.listbox.selectedOptions.map(option => option.id).join(';');
      this.setupListboxObserver();
      this.isInitialized = true;
    }

    /**
     * Refresh the list items and default values
     * @param firstRendering 
     */
    public refresh(firstRendering: boolean = false) {
      this.listbox.multiple = (this.container.hasAttribute('multiple')) ?? false;

      // Set initial selected options based on the current state
      if (this.listbox.multiple && this.listbox.options) {
        const selectedIds = this.listbox.selectedOptions.map(option => option.id);
        for (let i = 0; i < this.listbox.options.length; i++) {
          const option = this.listbox.options[i];
          option.multiple = true;
          option.selected = selectedIds.find(id => id === option.id) !== undefined;
        }
      }

      // If disabled or readonly, do not set tab index
      if (this.container.hasAttribute('disabled') || this.container.hasAttribute('readonly')) {
        this.listbox.querySelectorAll('fluent-option[tabindex]').forEach(option => option.removeAttribute('tabindex'));
        return;
      }

      // Preserve an eligible tab stop or use the first enabled, visible option so autofocus never targets an unavailable item.
      const items = this.getItems().filter(option => !option.disabled && !option.hidden && option.getClientRects().length > 0 && getComputedStyle(option).visibility === 'visible');
      const activeItem = items.find(option => option.tabIndex === 0) ?? items[0];

      for (const option of this.getItems()) {
        const tabIndex = option === activeItem ? 0 : -1;
        if (option.tabIndex !== tabIndex) {
          option.tabIndex = tabIndex;
        }
      }

      this.raiseOptionsRefreshedEvent();
    }

    /**
     * Handles keyboard events for the ListBoxContainer.
     * @param e The keyboard event.
     * @returns Whether the event was handled.
     */
    private keydownHandler = (e: KeyboardEvent): boolean | void => {

      if (!this.hasItems()) {
        return;
      }

      if (this.container.hasAttribute('disabled') || this.container.hasAttribute('readonly')) {
        return;
      }

      switch (e.key) {
        case 'ArrowUp': {
          e.preventDefault();
          this.activeIndex--;
          break;
        }

        case 'ArrowDown': {
          e.preventDefault();
          this.activeIndex++;
          break;
        }

        case ' ':
        case 'Enter': {
          e.preventDefault();
          const activeItem = this.activeItem;


          if (activeItem) {
            if (this.listbox.multiple) {
              activeItem.selected = !activeItem.selected;
            }
            else {
              activeItem.selected = true;
              this.unselectAllExcept(activeItem);
            }
            this.raiseSelectedOptionsChangeEvent();
          }
          break;
        }
      }

      return true;
    }

    /**
     * Unselects all options except the specified one.
     * @param selectedOption
     */
    private unselectAllExcept(selectedOption: FluentUIComponents.DropdownOption) {
      this.getItems().forEach(option => {
        if (option !== selectedOption) {
          option.selected = false;
        }
      });
    }

    /**
     * Gets the items of the ListBoxContainer.
     * @returns The list of items in the ListBoxContainer.
     */
    private getItems = (): FluentUIComponents.DropdownOption[] => {
      return Array.from(this.listbox.querySelectorAll('fluent-option'));
    }

    /**
     * Checks if the ListBoxContainer has any items.
     * @returns True if the ListBoxContainer has items, false otherwise.
     */
    private hasItems = (): boolean => {
      return this.listbox.querySelectorAll('fluent-option').length > 0;
    }

    /** 
     * Gets the active index of the ListBoxContainer. 
    */
    private get activeIndex(): number {
      const items = this.getItems();
      const activeIndex = items.findIndex(i => i.hasAttribute('active'));

      if (activeIndex >= 0) {
        return activeIndex;
      }

      return items.findIndex(i => i.tabIndex === 0);
    }

    /**
     * Sets the active index of the ListBoxContainer.
     */
    private set activeIndex(index: number) {
      const items = this.getItems();

      if (index < 0) {
        index = 0;
      }

      if (index >= items.length) {
        index = items.length - 1;
      }

      for (let i = 0; i < items.length; i++) {
        items[i].tabIndex = (i === index) ? 0 : -1;
        if (i === index) {
          items[i].focus();
        }
      }

    }

    /**
     * Gets the active item of the ListBoxContainer.
     * @returns The active item in the ListBoxContainer, or null if there is no active item.
     */
    private get activeItem(): FluentUIComponents.DropdownOption | null {
      const items = this.getItems();
      return items[this.activeIndex] || null;
    }

    /**
     * Sets up a single MutationObserver to detect listbox option changes and container state changes.
     */
    private setupListboxObserver = (): void => {

      const observer = new MutationObserver((mutations) => {
        let hasSelectedOptionsChanged = false;
        let hasNewRemovedOptions = false;
        let hasInteractionStateChanged = false;

        mutations.forEach(mutation => {

          if (mutation.type === 'attributes' && mutation.target === this.container) {
            hasInteractionStateChanged = true;
          }

          // Detect attribute changes on child nodes (fluent-option elements)
          if (mutation.type === 'attributes' && mutation.target !== this.listbox) {
            const target = mutation.target as FluentUIComponents.DropdownOption;
            const isSelectedAttribute = mutation.attributeName === 'current-selected' || mutation.attributeName === 'selected';
            if (target.tagName === 'FLUENT-OPTION' && isSelectedAttribute) {

              hasSelectedOptionsChanged = true;
            }
          }

          // Detect when child nodes are added or removed
          if (mutation.type === 'childList') {
            hasNewRemovedOptions = true;
          }
        });

        if (hasInteractionStateChanged) {
          this.refresh(false);
        }

        if (hasNewRemovedOptions) {
          // Defer to allow FluentUI component to update its internal options array
          queueMicrotask(() => {
            setTimeout(() => {
              this.refresh(false);
            }, 50);
          });
        }

        if (hasSelectedOptionsChanged) {
          // Blazor renders update the selection baseline without echoing it back to the server.
          this.lastSelectedOptions = this.listbox.selectedOptions.map(option => option.id).join(';');
        }
      });

      observer.observe(this.listbox, {
        attributes: true,
        attributeFilter: ['current-selected', 'selected'],
        subtree: true,
        childList: true
      });

      observer.observe(this.container, {
        attributes: true,
        attributeFilter: ['disabled', 'readonly']
      });
    }

    /**
     * Raises the optionsrefreshed event, only when the container is used by an autocomplete,
     * so the autocomplete can restore its hover state on the refreshed options.
     */
    private raiseOptionsRefreshedEvent = (): void => {

      if (!this.container.hasAttribute('auto-complete')) {
        return;
      }

      const event = new CustomEvent('optionsrefreshed', {
        bubbles: true,
        composed: true
      });

      this.container.dispatchEvent(event);
    }

    /**
     * Raises the listboxchange event when a user changes the selected options.
     */
    private raiseSelectedOptionsChangeEvent = (): void => {

      if (!this.isInitialized) {
        return;
      }

      const currentSelectedOptions = this.listbox.selectedOptions.map(option => option.id).join(';');

      // Skip if the selection hasn't actually changed.
      if (currentSelectedOptions === this.lastSelectedOptions) {
        return;
      }

      this.lastSelectedOptions = currentSelectedOptions;

      const event = new CustomEvent('listboxchange', {
        bubbles: true,
        composed: true,
        detail: {
          selectedOptions: currentSelectedOptions
        }
      });

      this.container.dispatchEvent(event);
    }

  }
}
