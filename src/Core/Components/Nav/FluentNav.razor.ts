export namespace Microsoft.FluentUI.Blazor.Nav {

  // Fluent motion tokens (matching React's motionTokens)
  const DURATION_FAST = 100;
  const DURATION_ULTRA_SLOW = 500;
  const CURVE_DECELERATE_MID = 'cubic-bezier(0, 0, 0, 1)';
  const CURVE_ACCELERATE_MIN = 'cubic-bezier(0.8, 0, 0.78, 1)';
  const NAV_ITEM_SELECTOR = '.fluent-navitem, .fluent-navcategoryitem';

  /**
   * Calculates animation duration based on item count (like React's NavGroupMotion)
   */
  function calculateDuration(itemCount: number, isSmallDensity: boolean): number {
    const durationPerItem = isSmallDensity ? 15 : 25;
    const baseDuration = DURATION_FAST + itemCount * durationPerItem;
    return Math.min(baseDuration, DURATION_ULTRA_SLOW);
  }

  /**
   * Creates keyframes for expand/collapse animation
   * Keyframes are defined once and can be reversed for collapse.
   */
  function createKeyframes(height: number): Keyframe[] {
    return [
      {
        minHeight: 0,
        height: 0
      },
      {
        minHeight: `${height}px`,
        height: `${height}px`
      }
    ];
  }


  /**
   * Animates expansion of a category group element using Web Animations API.
   */
  export function AnimateExpand(groupId: string, density: string = 'medium'): void {
    const group = document.getElementById(groupId) as HTMLElement;
    if (!group) return;

    group.getAnimations().forEach(anim => anim.cancel());

    const computedStyles = window.getComputedStyle(group);
    const isAlreadyVisible = computedStyles.overflow === 'visible';

    if (isAlreadyVisible) {
      group.style.height = 'auto';
      group.style.minHeight = 'auto';
      group.style.opacity = '1';
      group.style.overflow = 'visible';
      return;
    }

    const itemCount = group.children.length;
    const isSmallDensity = density === 'small';
    const targetHeight = group.scrollHeight;
    const duration = calculateDuration(itemCount, isSmallDensity);

    const keyframes = createKeyframes(targetHeight);

    group.style.overflowY = 'hidden';
    group.style.overflowX = 'visible';

    const animation = group.animate(keyframes, {
      duration: duration,
      easing: CURVE_DECELERATE_MID,
      fill: 'forwards'
    });

    animation.onfinish = () => {
      group.style.height = 'auto';
      group.style.minHeight = 'auto';
      group.style.opacity = '1';
      group.style.overflow = 'visible';

      const nav = group.closest('.fluent-nav') as HTMLElement;
      if (nav) UpdateTabIndices(nav);
    };
  }

  /**
   * Animates collapse of a category group element using Web Animations API.
   * Returns a Promise that resolves when the animation completes.
   */
  export function AnimateCollapse(groupId: string, density: string = 'medium'): Promise<void> {
    return new Promise((resolve) => {
      const group = document.getElementById(groupId) as HTMLElement;
      if (!group) {
        resolve();
        return;
      }

      group.getAnimations().forEach(anim => anim.cancel());

      const itemCount = group.children.length;
      const isSmallDensity = density === 'small';
      const currentHeight = group.scrollHeight;
      const duration = calculateDuration(itemCount, isSmallDensity);

      const keyframes = [...createKeyframes(currentHeight)].reverse();

      group.style.overflowY = 'hidden';
      group.style.overflowX = 'visible';

      const animation = group.animate(keyframes, {
        duration: duration,
        easing: CURVE_ACCELERATE_MIN,
        fill: 'forwards'
      });

      animation.onfinish = () => {
        group.style.height = '0px';
        group.style.minHeight = '0px';
        group.style.opacity = '0';

        const nav = group.closest('.fluent-nav') as HTMLElement;
        if (nav) UpdateTabIndices(nav);

        resolve();
      };
    });
  }

  interface NavController {
    abortController: AbortController;
    observer: MutationObserver;
  }

  const _navControllers = new Map<string, NavController>();

  /**
   * Initializes keyboard navigation and roving tabindex for the nav menu.
   */
  export function Initialize(navId: string): void {
     const nav = document.getElementById(navId);
    if (!nav) return;

    // Clean up any previous listeners/observer for this nav
    Dispose(navId);

    const abortController = new AbortController();
    const { signal } = abortController;

    // Items can be rendered after initialization (@if, async data, AuthorizeView...).
    // Blazor applies DOM changes in batches: coalesce them into a single pass.
    let pending = false;
    const observer = new MutationObserver(() => {
      if (pending) return;
      pending = true;
      queueMicrotask(() => {
        pending = false;
        AssociateSectionHeaders(nav);
      });
    });

    // `attributeFilter` implies `attributes: true`.
    // `aria-describedby` is observed because Blazor overwrites it when a developer-provided value changes.
    observer.observe(nav, { childList: true, subtree: true, attributeFilter: ['aria-describedby'] });

    _navControllers.set(navId, { abortController, observer });

    AssociateSectionHeaders(nav);
    UpdateTabIndices(nav);

    nav.addEventListener('keydown', (e: KeyboardEvent) => {
      if (e.key === 'ArrowDown' || e.key === 'ArrowUp' || e.key === 'Home' || e.key === 'End') {
        const target = e.target as HTMLElement;
        if (!target || (!target.classList.contains('fluent-navitem') && !target.classList.contains('fluent-navcategoryitem'))) {
          return;
        }

        const items = getVisibleItems(nav);
        if (items.length === 0) return;

        const currentIndex = items.indexOf(target);
        if (currentIndex === -1) return;

        e.preventDefault();

        let nextIndex = currentIndex;
        if (e.key === 'ArrowDown') {
          nextIndex = (currentIndex + 1) % items.length;
        } else if (e.key === 'ArrowUp') {
          nextIndex = (currentIndex - 1 + items.length) % items.length;
        } else if (e.key === 'Home') {
          nextIndex = 0;
        } else if (e.key === 'End') {
          nextIndex = items.length - 1;
        }

        items[nextIndex].focus();
      }
    }, { signal });

    nav.addEventListener('focusin', (e: FocusEvent) => {
      const target = e.target as HTMLElement;
      if (target.classList.contains('fluent-navitem') || target.classList.contains('fluent-navcategoryitem')) {
        UpdateTabIndices(nav, target);
      }
    }, { signal });
  }

  /**
   * Removes event listeners added by Initialize and cleans up resources.
   */
  export function Dispose(navId: string): void {
    _navControllers.get(navId)?.abortController.abort();
    _navControllers.get(navId)?.observer.disconnect();
    _navControllers.delete(navId);
  }

  /**
   * Adds the id of the preceding section header to the `aria-describedby` of each nav item.
   */
  function AssociateSectionHeaders(nav: HTMLElement): void {
    // Top-level entries of the nav: section headers, dividers, items and categories
    const entries = Array.from(nav.querySelectorAll<HTMLElement>(':scope > ul > li'));

    // All section header ids of this nav (used to identify the ids owned by this function)
    const headerIds = new Set(
      entries
        .map(li => li.querySelector<HTMLElement>(':scope > .fluent-navsectionheader')?.id)
        .filter((id): id is string => !!id));

    // Id of the current section header (null = no section)
    let sectionId: string | null = null;

    for (const entry of entries) {
      // A section header starts a new section
      const header = entry.querySelector<HTMLElement>(':scope > .fluent-navsectionheader');
      if (header) {
        sectionId = header.id;
        continue;
      }

      // A divider ends the current section
      if (entry.querySelector(':scope > fluent-divider')) {
        sectionId = null;
        continue;
      }

      // Item or category (including its sub-items)
      for (const item of Array.from(entry.querySelectorAll<HTMLElement>(NAV_ITEM_SELECTOR))) {
        const current = item.getAttribute('aria-describedby') ?? '';

        // Keep developer-provided ids, remove any section header id, then add the current section id
        const ids = current.split(/\s+/).filter(id => id && !headerIds.has(id));
        if (sectionId) {
          ids.push(sectionId);
        }

        // Only update the DOM when the value actually changes
        const value = ids.join(' ');
        if (value === current) {
          continue;
        }

        if (value) {
          item.setAttribute('aria-describedby', value);
        } else {
          item.removeAttribute('aria-describedby');
        }
      }
    }
  }

  function getVisibleItems(nav: HTMLElement): HTMLElement[] {
    return Array.from(nav.querySelectorAll('.fluent-navitem, .fluent-navcategoryitem'))
      .filter(el => {
        if ((el as HTMLElement).classList.contains('disabled')) return false;
        const parentGroup = el.closest('.fluent-navsubitemgroup');
        return !parentGroup || parentGroup.classList.contains('expanded');
      }) as HTMLElement[];
  }

  function UpdateTabIndices(nav: HTMLElement, activeItem: HTMLElement | null = null): void {
    const items = Array.from(nav.querySelectorAll('.fluent-navitem, .fluent-navcategoryitem')) as HTMLElement[];
    const visibleItems = getVisibleItems(nav);

    if (!activeItem) {
      activeItem = visibleItems.find(el => el.classList.contains('active')) || visibleItems[0];
    }

    items.forEach(el => {
      if (el === activeItem) {
        el.setAttribute('tabindex', '0');
      } else {
        el.setAttribute('tabindex', '-1');
      }
    });
  }
}
