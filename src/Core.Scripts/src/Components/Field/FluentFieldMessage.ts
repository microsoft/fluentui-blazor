/**
 * Ties the message of a fluent-field to the control that receives focus, so assistive technologies
 * read the message and the invalid state when the control is focused.
 *
 * fluent-field only sets `aria-labelledby` on its input. The message slot is shown visually but is not
 * the control's description, and `aria-invalid` set by Blazor lands on the custom element host, while the
 * focused node can be an element in its shadow root (fluent-text-input) or a slotted control (fluent-dropdown).
 * ID references can't cross a shadow root, so the message elements are assigned with ARIA element reflection
 * (`ariaDescribedByElements`), which may reference elements of the host's tree from inside the shadow root.
 */
export namespace Microsoft.FluentUI.Blazor.Components.Field {

  interface FieldElement extends HTMLElement {
    input?: HTMLElement;
    getLabelableInput?: () => Promise<HTMLElement | null>;
  }

  interface ControlHost extends HTMLElement {
    control?: HTMLElement;
  }

  interface AriaReflection {
    ariaDescribedByElements?: Element[] | null;
  }

  // Marks an `aria-invalid` attribute added by this module, so only that one is ever removed.
  const ownedMarker = 'data-field-invalid';

  // Controls a field can wrap in a plain container.
  const focusableSelector = 'fluent-checkbox, fluent-radio, fluent-switch, fluent-text-input, fluent-textarea, input, select, textarea';

  // Watches the `aria-invalid` attribute that Blazor sets on the slotted input, per field.
  // Message slots that already relink the field when their content changes.
  const observedSlots = new WeakSet<HTMLSlotElement>();

  const invalidObservers = new WeakMap<FieldElement, { input: HTMLElement; observer: MutationObserver }>();

  /**
   * Links the field's messages and invalid state to the focusable control of its input.
   * Safe to call again: it recomputes everything from the current DOM.
   * @param field The fluent-field element.
   */
  export async function linkMessages(field: FieldElement): Promise<void> {
    const input = field.input;
    if (!input) {
      return;
    }

    observeInvalidAttribute(field, input);
    observeMessageSlot(field);

    // fluent-dropdown resolves to its slotted control; other inputs resolve to themselves.
    const labelable = (await field.getLabelableInput?.()) ?? input;
    const targets = getFocusTargets(labelable);
    if (!targets.length) {
      return;
    }

    const messages = getMessages(field);

    // An `aria-invalid` added here (marked) is not Blazor's: it doesn't count as the input being invalid.
    const blazorInvalid = input.getAttribute('aria-invalid') === 'true' && !input.hasAttribute(ownedMarker);
    const invalid = blazorInvalid
      || messages.some(message => message.dataset.messageState === 'error');

    for (const target of targets) {
      if ('ariaDescribedByElements' in target) {
        (target as AriaReflection).ariaDescribedByElements = messages.length ? messages : null;
      }

      setInvalid(target, invalid);
    }
  }

  /**
   * Gets the elements assigned to the message slot.
   * `messageSlot` of fluent-field only lists elements with a `flag` attribute (its own validity messages),
   * so the messages rendered by Blazor are read from the slot itself.
   */
  function getMessages(field: FieldElement): HTMLElement[] {
    const slot = field.shadowRoot?.querySelector<HTMLSlotElement>('slot[name="message"]');
    return (slot?.assignedElements() ?? []).filter((element): element is HTMLElement => element instanceof HTMLElement);
  }

  /**
   * Relinks when a message is added, replaced or removed. `messageSlotChanged` isn't enough for this,
   * because the filtered `messageSlot` list doesn't change for messages without a `flag` attribute.
   */
  function observeMessageSlot(field: FieldElement): void {
    const slot = field.shadowRoot?.querySelector<HTMLSlotElement>('slot[name="message"]');
    if (!slot || observedSlots.has(slot)) {
      return;
    }

    observedSlots.add(slot);
    slot.addEventListener('slotchange', () => void linkMessages(field));
  }

  /**
   * Sets or removes `aria-invalid` on a focus target. An attribute rendered by Blazor is never removed:
   * only the one added here (marked with `data-field-invalid`) is.
   * Nothing is written when the value is already right, so the attribute observer doesn't loop.
   */
  function setInvalid(target: HTMLElement, invalid: boolean): void {
    const current = target.getAttribute('aria-invalid') === 'true';
    if (invalid && !current) {
      target.setAttribute('aria-invalid', 'true');
      target.setAttribute(ownedMarker, '');
    } else if (!invalid && current && target.hasAttribute(ownedMarker)) {
      target.removeAttribute('aria-invalid');
      target.removeAttribute(ownedMarker);
    }
  }

  /**
   * Gets the elements that receive focus: the inner control of components that render one in their
   * shadow root (fluent-text-input, fluent-textarea), otherwise the element itself.
   * When the field wraps several controls in a plain container (a group of checkboxes or radios),
   * each of them is a target.
   */
  function getFocusTargets(element: HTMLElement): HTMLElement[] {
    if (element.slot === 'input' && element.localName === 'div' && !element.hasAttribute('tabindex')) {
      return Array.from(element.querySelectorAll<HTMLElement>(focusableSelector)).map(getFocusTarget);
    }

    return [getFocusTarget(element)];
  }

  function getFocusTarget(element: HTMLElement): HTMLElement {
    const control = (element as ControlHost).control;
    return control instanceof HTMLElement ? control : element;
  }

  /**
   * Blazor toggles `aria-invalid` on the input when the edit context is validated, without always
   * changing the message slot (for example a second refused submit), so the link is refreshed then too.
   */
  function observeInvalidAttribute(field: FieldElement, input: HTMLElement): void {
    const existing = invalidObservers.get(field);
    if (existing?.input === input) {
      return;
    }

    existing?.observer.disconnect();
    const observer = new MutationObserver(() => void linkMessages(field));
    observer.observe(input, { attributes: true, attributeFilter: ['aria-invalid'] });
    invalidObservers.set(field, { input, observer });
  }
}
