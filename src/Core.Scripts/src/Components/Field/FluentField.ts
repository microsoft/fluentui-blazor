import { Updates } from '@microsoft/fast-element';

export namespace Microsoft.FluentUI.Blazor.Components.Field {

  /** Apply field validation to the focus target, not just its web component host. */
  export async function setFieldMessage(id: string, fieldId: string | null, description: string | null, invalid: string | null): Promise<void> {
    // FAST inserts the dropdown's slotted control during its next update.
    await Updates.next();
    const host = document.getElementById(id);
    if (!host) {
      return;
    }

    const target = 'control' in host && host.control instanceof HTMLElement ? host.control : host;
    target.ariaInvalid = invalid;

    const messages: Element[] = [];
    let field = fieldId ? document.getElementById(fieldId) : host.closest('fluent-field');
    while (field) {
      const message = field.querySelector(':scope > [slot="message"]:not(:empty)');
      if (message) {
        messages.push(message);
      }
      field = field.parentElement?.closest('fluent-field') ?? null;
    }

    // Element references also work across the shadow boundary and need no message IDs.
    if (messages.length || target.getRootNode() !== host.getRootNode()) {
      const hints = description?.split(/\s+/)
        .map(id => document.getElementById(id))
        .filter(element => element !== null) ?? [];
      target.ariaDescribedByElements = [...hints, ...messages];
    } else if (description) {
      target.setAttribute('aria-describedby', description);
    } else {
      target.removeAttribute('aria-describedby');
    }
  }
}
