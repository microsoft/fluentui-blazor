export namespace Microsoft.FluentUI.Blazor.Components.KeyCode {

  function getKeyCodeValues(keyCode: number): string[] {
    if (keyCode >= 48 && keyCode <= 57) {
      const digit = String(keyCode - 48);
      return [digit, `Digit${digit}`];
    }

    if (keyCode >= 65 && keyCode <= 90) {
      const letter = String.fromCharCode(keyCode);
      return [letter, letter.toLowerCase(), `Key${letter}`];
    }

    if (keyCode >= 96 && keyCode <= 105) {
      const digit = String(keyCode - 96);
      return [digit, `Numpad${digit}`];
    }

    const values: Record<number, string[]> = {
      8: ['Backspace'],
      9: ['Tab'],
      13: ['Enter'],
      16: ['Shift'],
      17: ['Control', 'Ctrl'],
      18: ['Alt'],
      27: ['Escape'],
      32: [' ', 'Space'],
      33: ['PageUp'],
      34: ['PageDown'],
      35: ['End'],
      36: ['Home'],
      37: ['ArrowLeft'],
      38: ['ArrowUp'],
      39: ['ArrowRight'],
      40: ['ArrowDown'],
      45: ['Insert'],
      46: ['Delete'],
      58: ['.', 'Period'],
      59: [';', 'Semicolon'],
      60: ['`', 'Backquote'],
      61: ['=', 'Equal'],
      63: ['-', 'Minus'],
      106: ['*', 'Multiply'],
      107: ['+', 'Add'],
      108: ['Decimal'],
      109: ['-', 'Subtract'],
      110: ['.', 'Decimal'],
      111: ['/', 'Divide'],
      160: ['[', 'BracketLeft'],
      161: [']', 'BracketRight'],
      163: ['`', 'Backquote'],
      164: ['\\', 'Backslash'],
      165: ["'", 'Quote'],
      186: [';', 'Semicolon'],
      187: ['=', 'Equal'],
      188: [',', 'Comma'],
      189: ['-', 'Minus'],
      190: ['.', 'Period'],
      191: ['/', 'Slash'],
      192: ['`', 'Backquote'],
      219: ['[', 'BracketLeft'],
      220: ['\\', 'Backslash'],
      221: [']', 'BracketRight'],
      222: ["'", 'Quote'],
      223: ['`', 'Backquote'],
      224: ['Meta'],
      225: ['AltGraph']
    };

    return values[keyCode] ?? [];
  }

  function findMatchingKeyCode(eventKey: string, keyCode: number, codes: any): number {
    if (codes.includes(keyCode)) {
      return keyCode;
    }

    for (const code of codes) {
      const numericCode = Number(code);
      if (!Number.isInteger(numericCode)) {
        continue;
      }

      if (getKeyCodeValues(numericCode).some(value =>
        value === eventKey || (/^[a-z]$/i.test(eventKey) && value.toLowerCase() === eventKey.toLowerCase()))) {
        return numericCode;
      }
    }

    return keyCode;
  }

  /**
   * Registers a key code event handler for the specified element.
   * This function integrates with the FluentKeyCode Blazor component to handle key events such as KeyDown and KeyUp.
   *
   * @param globalDocument - Indicates whether the event handler should be applied globally to the document or to a specific element.
   * @param eventNames - A semicolon-separated list of event names to listen for (e.g., "KeyDown;KeyUp").
   * @param id - The ID of the target element. Ignored if `elementRef` is provided.
   * @param elementRef - A reference to the target DOM element. If null, the element is resolved using the `id`.
   * @param onlyCodes - A list of key codes to exclusively allow for event handling.
   * @param excludeCodes - A list of key codes to ignore during event handling.
   * @param stopPropagation - If true, prevents further propagation of the event in the DOM.
   * @param preventDefault - If true, prevents the default action associated with the event.
   * @param preventDefaultOnly - A list of key codes for which the default action should be prevented.
   * @param dotNetHelper - A .NET object reference used to invoke Blazor methods asynchronously.
   * @param preventMultipleKeydown - If true, prevents multiple KeyDown events from being fired consecutively.
   * @param stopRepeat - If true, prevents handling of repeated key events when a key is held down.
   * @returns A unique event ID that can be used to unregister the event handler later.
  */
  export function RegisterKeyCode(
    globalDocument: boolean,
    eventNames: string,
    id: string,
    elementRef: any,
    onlyCodes: any,
    excludeCodes: any,
    stopPropagation: boolean,
    preventDefault: boolean,
    preventDefaultOnly: any,
    dotNetHelper: any,
    preventMultipleKeydown: boolean,
    stopRepeat: boolean) {

    const element = globalDocument
      ? document
      : elementRef == null ? document.getElementById(id) : elementRef;

    if ((document as any)._fluentKeyCodeEvents == null) {
      (document as any)._fluentKeyCodeEvents = {};
    }

    if (!!element) {

      const eventId = Math.random().toString(36).slice(2);
      let fired = false;
      const matchedKeyCodes = new Map<string, number>();

      const handlerKeydown = function (e: KeyboardEvent) {
        if (!fired || !preventMultipleKeydown) {
          fired = true;
          return handler(e, "OnKeyDownRaisedAsync");
        }
      }

      const handlerKeyup = function (e: KeyboardEvent) {
        fired = false;
        return handler(e, "OnKeyUpRaisedAsync");
      }

      const handler = function (event: KeyboardEvent, netMethod: string) {
        const e = new SafeKeyboardEvent(event);
        const rawKeyCode = e.keyCode;
        const physicalKey = e.code || `${e.location}:${rawKeyCode}`;
        const isKeyUp = netMethod === "OnKeyUpRaisedAsync";
        const keyCode = isKeyUp
          ? matchedKeyCodes.get(physicalKey) ?? rawKeyCode
          : rawKeyCode;

        if (isKeyUp) {
          matchedKeyCodes.delete(physicalKey);
        }

        if (stopRepeat && e.repeat) {
          return;
        }

        if (!!dotNetHelper && !!dotNetHelper.invokeMethodAsync) {
          const targetId = e.targetId;

          const excludeCode = excludeCodes.length > 0
            ? findMatchingKeyCode(e.key, keyCode, excludeCodes)
            : keyCode;
          const preventDefaultCode = preventDefaultOnly.length > 0
            ? findMatchingKeyCode(e.key, keyCode, preventDefaultOnly)
            : keyCode;
          const isPreventDefault = preventDefault || (
            preventDefaultOnly.length > 0 && (
              preventDefaultOnly.includes(keyCode) || preventDefaultCode !== keyCode
            )
          );
          const isStopPropagation = stopPropagation;

          // All or Include only
          const matchingKeyCode = onlyCodes.length > 0
            ? findMatchingKeyCode(e.key, keyCode, onlyCodes)
            : keyCode;

          if (!isKeyUp) {
            const matchedKeyCode = matchingKeyCode !== rawKeyCode
              ? matchingKeyCode
              : preventDefaultCode !== rawKeyCode
                ? preventDefaultCode
                : excludeCode !== rawKeyCode
                  ? excludeCode
                  : keyCode;
            matchedKeyCodes.set(physicalKey, matchedKeyCode);
          }

          // Exclude
          if (excludeCodes.length > 0 && (
            excludeCodes.includes(keyCode) || excludeCode !== keyCode
          )) {
            if (isPreventDefault) {
              e.preventDefault();
            }
            if (isStopPropagation) {
              e.stopPropagation();
            }
            return;
          }

          if (onlyCodes.length == 0 || onlyCodes.includes(keyCode) || matchingKeyCode !== keyCode) {
            if (isPreventDefault) {
              e.preventDefault();
            }
            if (isStopPropagation) {
              e.stopPropagation();
            }
            dotNetHelper.invokeMethodAsync(netMethod, matchingKeyCode, e.key, e.ctrlKey, e.shiftKey, e.altKey, e.metaKey, e.location, targetId, e.repeat);
            return;
          }
        }
      };

      if (preventMultipleKeydown || (!!eventNames && eventNames.includes("KeyDown"))) {
        element.addEventListener('keydown', handlerKeydown)
      }
      if (preventMultipleKeydown || (!!eventNames && eventNames.includes("KeyUp"))) {
        element.addEventListener('keyup', handlerKeyup)
      }
      (document as any)._fluentKeyCodeEvents[eventId] = { source: element, handlerKeydown, handlerKeyup };

      return eventId;
    }

    return "";
  }

  /**
   * Unregisters a key code event handler for the specified event ID.
   * @param eventId
   */
    export function UnregisterKeyCode(eventId: string) {
      const events = (document as any)._fluentKeyCodeEvents;
      const keyEvent = events?.[eventId];

      if (!keyEvent) {
          return;
      }

      const element = keyEvent.source;

      if (element && keyEvent.handlerKeydown) {
          element.removeEventListener("keydown", keyEvent.handlerKeydown);
      }

      if (element && keyEvent.handlerKeyup) {
          element.removeEventListener("keyup", keyEvent.handlerKeyup);
      }

      delete events[eventId];
    }

  /**
   * A safe, read-only snapshot of the fields needed from a keyboard event, guaranteed
   * to have valid types even when the source event is missing properties (e.g. a
   * synthetic or malformed event dispatched instead of a real KeyboardEvent).
   */
  class SafeKeyboardEvent {
    private readonly source: KeyboardEvent;

    constructor(event: KeyboardEvent) {
      const ev = event as any;
      this.source = event;
      this.keyCode = SafeKeyboardEvent.toSafeInt(ev.which ?? ev.keyCode ?? ev.charCode);
      this.key = SafeKeyboardEvent.toSafeString(ev.key);
      this.ctrlKey = SafeKeyboardEvent.toSafeBool(ev.ctrlKey);
      this.shiftKey = SafeKeyboardEvent.toSafeBool(ev.shiftKey);
      this.altKey = SafeKeyboardEvent.toSafeBool(ev.altKey);
      this.metaKey = SafeKeyboardEvent.toSafeBool(ev.metaKey);
      this.location = SafeKeyboardEvent.toSafeInt(ev.location);
      this.repeat = SafeKeyboardEvent.toSafeBool(ev.repeat);
      this.code = SafeKeyboardEvent.toSafeString(ev.code);
      this.targetId = SafeKeyboardEvent.toSafeString(ev.currentTarget?.id);
    }

    readonly keyCode: number;
    readonly key: string;
    readonly ctrlKey: boolean;
    readonly shiftKey: boolean;
    readonly altKey: boolean;
    readonly metaKey: boolean;
    readonly location: number;
    readonly repeat: boolean;
    readonly code: string;
    readonly targetId: string;

    preventDefault(): void {
      this.source.preventDefault();
    }

    stopPropagation(): void {
      this.source.stopPropagation();
    }

    private static toSafeString(value: unknown): string {
      return typeof value === "string" ? value : "";
    }

    private static toSafeInt(value: unknown): number {
      const result = Number(value);
      return Number.isInteger(result) ? result : 0;
    }

    private static toSafeBool(value: unknown): boolean {
      return typeof value === "boolean" ? value : false;
    }
  }
}
