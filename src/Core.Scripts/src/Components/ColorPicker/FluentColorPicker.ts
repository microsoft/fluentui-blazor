import { DotNet } from "../../d-ts/Microsoft.JSInterop";

type DragTarget = 'square' | 'hue';

interface ColorPickerState {
  container: HTMLElement;
  popover: HTMLElement | null;
  keyDown: (e: KeyboardEvent) => void;
  popoverToggle: (e: Event) => void;
  hsv?: HsvState;
}

interface HsvState {
  hue: number;
  saturation: number;
  value: number;
  dotNetHelper: DotNet.DotNetObject;
  square: HTMLElement;
  hueBar: HTMLElement;
  squareIndicator: HTMLElement;
  hueIndicator: HTMLElement;

  // Currently active drag target (null when not dragging).
  dragging: DragTarget | null;

  // Listeners bound to the element itself (kept for the lifetime of the
  // component). Stored so they can be removed on Dispose.
  squareMouseDown: (e: MouseEvent) => void;
  hueMouseDown: (e: MouseEvent) => void;
  squareTouchStart: (e: TouchEvent) => void;
  hueTouchStart: (e: TouchEvent) => void;
  squareKeyDown: (e: KeyboardEvent) => void;
  hueKeyDown: (e: KeyboardEvent) => void;

  // Listeners bound to `document` only during an active drag.
  documentMouseMove: (e: MouseEvent) => void;
  documentMouseUp: () => void;
  documentTouchMove: (e: TouchEvent) => void;
  documentTouchEnd: () => void;
}

const states = new WeakMap<HTMLElement, ColorPickerState>();
const pendingFocus = new WeakMap<HTMLElement, HTMLElement>();
const inputPopover = '.fluent-color-picker-input + fluent-popover-b';

export namespace Microsoft.FluentUI.Blazor.Components.ColorPicker {

  function closeInputPopover(popover: Element): void {
    popover.setAttribute('opened', 'false');
    const input = popover.previousElementSibling?.querySelector<HTMLElement>('fluent-text-input');
    const control = input?.hasAttribute('hide-input') ? input.querySelector<SVGElement>('[role="button"]') : input;
    control?.focus();
  }

  function onKeyDown(e: KeyboardEvent, picker: ColorPickerState): void {
    const { container: group, popover, hsv } = picker;
    const focused = e.target as HTMLElement;
    const confirmHsv = e.key === 'Enter' && hsv && (focused === hsv.square || focused === hsv.hueBar);
    if (popover && !e.defaultPrevented && (e.key === 'Escape' || confirmHsv)) {
      e.preventDefault();
      if (confirmHsv) {
        selectHsvColor(hsv);
      }
      closeInputPopover(popover);
      return;
    }

    if (focused.getAttribute('role') !== 'radio') {
      return;
    }

    // Repeated arrows may arrive before the previous focus move has completed.
    const current = pendingFocus.get(focused) ?? focused;
    let target: HTMLElement | null = (e.key === ' ' || e.key === 'Enter') ? current : null;
    const direction = arrowDirection(e.key);

    if (direction) {
      const from = current.getBoundingClientRect();
      const verticalWheel = direction[1] !== 0 && group.getAttribute('view') === 'color-wheel';
      let bestScore = Infinity;

      group.querySelectorAll<HTMLElement>('[role="radio"]').forEach(item => {
        const to = item.getBoundingClientRect();
        const dx = (to.left + to.width / 2) - (from.left + from.width / 2);
        const dy = (to.top + to.height / 2) - (from.top + from.height / 2);

        const ahead = dx * direction[0] + dy * direction[1];
        if (ahead <= 1) {
          return;
        }

        // Staggered rows: aim half a hexagon left when moving down, right when moving up.
        const lateral = verticalWheel
          ? Math.abs(dx + direction[1] * from.width / 2)
          : 2 * Math.abs(dx * direction[1] + dy * direction[0]);
        const score = ahead + lateral;
        if (score < bestScore) {
          bestScore = score;
          target = item;
        }
      });
    }

    if (direction || target) {
      e.preventDefault();
    }

    if (target) {
      if (direction) {
        if (!target.hasAttribute('tabindex')) {
          target.tabIndex = -1;
        }
        // In the input popover a click commits the color and closes the picker.
        if (popover) {
          target.focus();
          return;
        }
        group.querySelector('[role="radio"][aria-checked="true"]')?.setAttribute('aria-checked', 'false');
        target.setAttribute('aria-checked', 'true');
        focusSelectedColor(focused, target);
      }
      // Blazor handles the click (selection) and moves the tabindex="0" to the selected color.
      target.dispatchEvent(new MouseEvent('click', { bubbles: true }));

      if (popover) {
        // Confirming the current color does not raise SelectedColorChanged.
        closeInputPopover(popover);
      }
    }
  }

  function focusSelectedColor(focused: HTMLElement, target: HTMLElement): void {
    pendingFocus.set(focused, target);
    // Allow a paint for the browser to expose the checked state to NVDA before sending focus.
    requestAnimationFrame(() => requestAnimationFrame(() => {
      if (pendingFocus.get(focused) !== target) {
        return;
      }

      pendingFocus.delete(focused);
      // Blazor can remove the previous SVG polygon's tabindex before this frame, dropping focus to the body.
      const lostTabStop = document.activeElement === document.body && !focused.hasAttribute('tabindex');
      if ((document.activeElement === focused || lostTabStop) && focused.isConnected && target.isConnected) {
        target.focus();
      }
    }));
  }

  // Returns the [x, y] screen direction of an arrow key, or null for other keys.
  function arrowDirection(key: string): [number, number] | null {
    switch (key) {
      case 'ArrowLeft': return [-1, 0];
      case 'ArrowRight': return [1, 0];
      case 'ArrowUp': return [0, -1];
      case 'ArrowDown': return [0, 1];
      default: return null;
    }
  }

  function clamp(value: number, max: number): number {
    return Math.max(0, Math.min(max, value));
  }

  // Exposes the current HSV values to screen readers.
  function updateAria(state: HsvState): void {
    const saturation = Math.round(state.saturation * 100);
    const brightness = Math.round(state.value * 100);
    state.square.setAttribute('aria-valuenow', `${saturation}`);
    state.square.setAttribute('aria-valuetext', `${saturation}%, ${brightness}%`);
    state.hueBar.setAttribute('aria-valuenow', `${Math.round(state.hue)}`);
  }

  // Only the HSV view is initialized by Blazor. Track all views as they enter and leave the DOM.
  const selector = '.fluent-color-picker';
  const observer = new MutationObserver(records => {
    for (const record of records) {
      record.removedNodes.forEach(updatePickers);
      record.addedNodes.forEach(updatePickers);
    }
  });
  observer.observe(document, { childList: true, subtree: true });
  document.querySelectorAll<HTMLElement>(selector).forEach(attachKeyboard);

  function updatePickers(node: Node): void {
    if (!(node instanceof HTMLElement)) {
      return;
    }

    const update = node.isConnected ? attachKeyboard : detachPicker;
    if (node.matches(selector)) {
      update(node);
    }
    if (node.childElementCount) {
      node.querySelectorAll<HTMLElement>(selector).forEach(update);
    }
  }

  function attachKeyboard(container: HTMLElement): ColorPickerState {
    const popover = container.closest<HTMLElement>(inputPopover);
    const existing = states.get(container);
    if (existing) {
      if (existing.popover !== popover) {
        existing.popover?.removeEventListener('fluentpopovertoggle', existing.popoverToggle);
        existing.popover = popover;
        popover?.addEventListener('fluentpopovertoggle', existing.popoverToggle);
      }
      return existing;
    }

    const picker: ColorPickerState = {
      container,
      popover,
      keyDown: e => onKeyDown(e, picker),
      popoverToggle: e => {
        if (e.target === picker.popover && e instanceof CustomEvent && e.detail.newState === 'open') {
          container.querySelector<HTMLElement>('[tabindex="0"]')?.focus();
        }
      },
    };
    states.set(container, picker);
    container.addEventListener('keydown', picker.keyDown);
    popover?.addEventListener('fluentpopovertoggle', picker.popoverToggle);
    return picker;
  }

  /**
   * Initializes the HSV color picker component.
   * @param dotNetHelper The .NET object reference for callbacks.
   * @param id The element ID of the color picker container.
   * @param initialHue Initial hue value (0-360).
   * @param initialSaturation Initial saturation value (0-1).
   * @param initialValue Initial brightness value (0-1).
   */
  export function Initialize(
    dotNetHelper: DotNet.DotNetObject,
    id: string,
    initialHue: number,
    initialSaturation: number,
    initialValue: number
  ): void {
    const container = document.getElementById(id);
    if (!container) {
      return;
    }

    const picker = attachKeyboard(container);
    detachHsv(picker);

    const square = container.querySelector('[part="canvas"]') as HTMLElement;
    const hueBar = container.querySelector('[part="hue-bar"]') as HTMLElement;
    const squareIndicator = container.querySelector('[part="indicator"]') as HTMLElement;
    const hueIndicator = container.querySelector('[part="hue-indicator"]') as HTMLElement;

    if (!square || !hueBar || !squareIndicator || !hueIndicator) {
      return;
    }

    const updateSquare = (saturation: number, value: number): void => {
      const state = picker.hsv;
      if (!state) {
        return;
      }

      state.saturation = clamp(saturation, 1);
      state.value = clamp(value, 1);

      state.squareIndicator.style.left = `${state.saturation * 100}%`;
      state.squareIndicator.style.top = `${(1 - state.value) * 100}%`;
      updateAria(state);

      selectHsvColor(state);
    };

    const updateHue = (hue: number): void => {
      const state = picker.hsv;
      if (!state) {
        return;
      }

      state.hue = clamp(hue, 360);
      state.square.style.backgroundColor = `hsl(${state.hue}, 100%, 50%)`;
      state.hueIndicator.style.top = `${state.hue / 360 * 100}%`;
      updateAria(state);

      selectHsvColor(state);
    };

    const onSquareMove = (clientX: number, clientY: number): void => {
      const rect = square.getBoundingClientRect();
      updateSquare((clientX - rect.left) / rect.width, 1 - (clientY - rect.top) / rect.height);
    };

    const onHueMove = (clientY: number): void => {
      const rect = hueBar.getBoundingClientRect();
      updateHue((clientY - rect.top) / rect.height * 360);
    };

    // ---- Document-level handlers (attached only during an active drag) ----

    const documentMouseMove = (e: MouseEvent): void => {
      const state = picker.hsv;
      if (!state || state.dragging === null) {
        return;
      }
      if (state.dragging === 'square') {
        onSquareMove(e.clientX, e.clientY);
      } else {
        onHueMove(e.clientY);
      }
    };

    const documentTouchMove = (e: TouchEvent): void => {
      const state = picker.hsv;
      if (!state || state.dragging === null || e.touches.length < 1) {
        return;
      }
      if (e.cancelable) {
        e.preventDefault();
      }
      const touch = e.touches[0];
      if (state.dragging === 'square') {
        onSquareMove(touch.clientX, touch.clientY);
      } else {
        onHueMove(touch.clientY);
      }
    };

    const stopDragging = (): void => {
      const state = picker.hsv;
      if (!state || state.dragging === null) {
        return;
      }
      state.dragging = null;
      document.removeEventListener('mousemove', state.documentMouseMove);
      document.removeEventListener('mouseup', state.documentMouseUp);
      document.removeEventListener('touchmove', state.documentTouchMove);
      document.removeEventListener('touchend', state.documentTouchEnd);
      document.removeEventListener('touchcancel', state.documentTouchEnd);
    };

    const documentMouseUp = (): void => stopDragging();
    const documentTouchEnd = (): void => stopDragging();

    const startDragging = (target: DragTarget): void => {
      const state = picker.hsv;
      if (!state || state.dragging !== null) {
        return;
      }
      state.dragging = target;
      document.addEventListener('mousemove', state.documentMouseMove);
      document.addEventListener('mouseup', state.documentMouseUp);
      document.addEventListener('touchmove', state.documentTouchMove, { passive: false });
      document.addEventListener('touchend', state.documentTouchEnd);
      document.addEventListener('touchcancel', state.documentTouchEnd);
    };

    // ---- Element-level handlers (attached for the lifetime of the picker) ----

    const squareMouseDown = (e: MouseEvent): void => {
      startDragging('square');
      onSquareMove(e.clientX, e.clientY);
    };

    const hueMouseDown = (e: MouseEvent): void => {
      startDragging('hue');
      onHueMove(e.clientY);
    };

    const squareTouchStart = (e: TouchEvent): void => {
      if (e.touches.length === 0) {
        return;
      }
      startDragging('square');
      onSquareMove(e.touches[0].clientX, e.touches[0].clientY);
    };

    const hueTouchStart = (e: TouchEvent): void => {
      if (e.touches.length === 0) {
        return;
      }
      startDragging('hue');
      onHueMove(e.touches[0].clientY);
    };

    // Arrow keys: 1% (saturation / brightness) or 1° (hue) per step, 10x with Shift.
    const squareKeyDown = (e: KeyboardEvent): void => {
      const state = picker.hsv;
      const direction = arrowDirection(e.key);
      if (state && direction) {
        e.preventDefault();
        const step = e.shiftKey ? 0.1 : 0.01;
        updateSquare(state.saturation + direction[0] * step, state.value - direction[1] * step);
      }
    };

    // The hue increases downwards, so the indicator follows the arrow (Up / Left: decrease, Down / Right: increase).
    const hueKeyDown = (e: KeyboardEvent): void => {
      const state = picker.hsv;
      const direction = arrowDirection(e.key);
      if (state && direction) {
        e.preventDefault();
        updateHue(state.hue + (direction[0] + direction[1]) * (e.shiftKey ? 10 : 1));
      }
    };

    const state: HsvState = {
      hue: initialHue,
      saturation: initialSaturation,
      value: initialValue,
      dotNetHelper,
      square,
      hueBar,
      squareIndicator,
      hueIndicator,
      dragging: null,
      squareMouseDown,
      hueMouseDown,
      squareTouchStart,
      hueTouchStart,
      squareKeyDown,
      hueKeyDown,
      documentMouseMove,
      documentMouseUp,
      documentTouchMove,
      documentTouchEnd,
    };

    picker.hsv = state;
    updateAria(state);

    // Attach element-level listeners only. Document-level listeners are
    // attached on demand in startDragging() and removed in stopDragging(),
    // so the page remains fully scrollable on mobile when no drag is active.
    square.addEventListener('mousedown', squareMouseDown);
    hueBar.addEventListener('mousedown', hueMouseDown);
    square.addEventListener('touchstart', squareTouchStart, { passive: true });
    hueBar.addEventListener('touchstart', hueTouchStart, { passive: true });
    square.addEventListener('keydown', squareKeyDown);
    hueBar.addEventListener('keydown', hueKeyDown);
  }

  /**
   * Disposes the color picker state and removes all event listeners.
   * @param id The element ID of the color picker container.
   */
  export function Dispose(id: string): void {
    const container = document.getElementById(id);
    if (container) {
      detachPicker(container);
    }
  }

  function detachPicker(container: HTMLElement): void {
    const picker = states.get(container);
    if (!picker) {
      return;
    }

    states.delete(container);
    picker.container.removeEventListener('keydown', picker.keyDown);
    picker.popover?.removeEventListener('fluentpopovertoggle', picker.popoverToggle);
    detachHsv(picker);
  }

  function detachHsv(picker: ColorPickerState): void {
    const state = picker.hsv;
    if (!state) {
      return;
    }

    // Remove element-level listeners.
    state.square.removeEventListener('mousedown', state.squareMouseDown);
    state.hueBar.removeEventListener('mousedown', state.hueMouseDown);
    state.square.removeEventListener('touchstart', state.squareTouchStart);
    state.hueBar.removeEventListener('touchstart', state.hueTouchStart);
    state.square.removeEventListener('keydown', state.squareKeyDown);
    state.hueBar.removeEventListener('keydown', state.hueKeyDown);

    // Remove any leftover document-level listeners (in case Dispose is
    // called mid-drag).
    document.removeEventListener('mousemove', state.documentMouseMove);
    document.removeEventListener('mouseup', state.documentMouseUp);
    document.removeEventListener('touchmove', state.documentTouchMove);
    document.removeEventListener('touchend', state.documentTouchEnd);
    document.removeEventListener('touchcancel', state.documentTouchEnd);

    picker.hsv = undefined;
  }

  function selectHsvColor(state: HsvState): void {
    const hex = hsvToHex(state.hue, state.saturation, state.value);
    state.dotNetHelper.invokeMethodAsync('FluentColorPicker.ColorChangedAsync', hex);
  }

  function hsvToHex(h: number, s: number, v: number): string {
    const c = v * s;
    const x = c * (1 - Math.abs((h / 60) % 2 - 1));
    const m = v - c;
    let r: number, g: number, b: number;

    if (h < 60) { r = c; g = x; b = 0; }
    else if (h < 120) { r = x; g = c; b = 0; }
    else if (h < 180) { r = 0; g = c; b = x; }
    else if (h < 240) { r = 0; g = x; b = c; }
    else if (h < 300) { r = x; g = 0; b = c; }
    else { r = c; g = 0; b = x; }

    const toHex = (n: number): string => Math.round((n + m) * 255).toString(16).padStart(2, '0');
    return `#${toHex(r)}${toHex(g)}${toHex(b)}`.toUpperCase();
  }
}
