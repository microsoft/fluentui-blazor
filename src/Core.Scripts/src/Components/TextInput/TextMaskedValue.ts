export interface AriaMaskedValue {
  unmaskedValue?: string;
  typedValue?: unknown;
}

export function getAriaValueText(displayedValue: string | undefined): string | null {
  const ariaValueText = displayedValue?.trim() ?? '';
  return ariaValueText.length > 0 ? ariaValueText : null;
}

export function getAriaValueNow(mask: AriaMaskedValue | undefined): string | null {
  const unmaskedValue = mask?.unmaskedValue?.trim() ?? '';

  if (unmaskedValue.length > 0) {
    const numericValue = Number(unmaskedValue);
    if (Number.isFinite(numericValue)) {
      return Object.is(numericValue, -0) ? '0' : unmaskedValue;
    }
  }

  const typedValue = mask?.typedValue;
  if (typeof typedValue === 'number' && Number.isFinite(typedValue)) {
    return Object.is(typedValue, -0) ? '0' : String(typedValue);
  }

  return null;
}
