import type { ValueConverter } from '@microsoft/fast-element';
import { Direction } from '@microsoft/fast-web-utilities';
import { getDirection } from '@fluentui/web-components';
import { format, formatLocale, formatPrefix } from 'd3-format';

/**
 * Creates an `Intl.NumberFormat` instance for the given locale, falling back to
 * the browser default when the locale string is not recognised by the JS runtime.
 *
 * C# culture names such as "zh-CHS" or "sr-Latn" are valid on .NET but are not
 * always accepted by `Intl`. Wrapping the constructor in a try/catch prevents an
 * unhandled `RangeError: invalid language tag` from crashing the chart render.
 */
export const createNumberFormat = (
  locale: string | undefined,
  options?: Intl.NumberFormatOptions,
): Intl.NumberFormat => {
  try {
    return new Intl.NumberFormat(locale, options);
  } catch {
    return new Intl.NumberFormat(undefined, options);
  }
};

/**
 * Locale-aware number-to-string conversion with the same fallback behaviour as
 * `createNumberFormat`. `Number.prototype.toLocaleString` throws a `RangeError`
 * for the same set of invalid C# culture names (e.g. "zh-CHS").
 */
export const formatLocaleNumber = (value: number, locale: string | undefined): string => {
  try {
    return createNumberFormat(locale).format(value);
  } catch {
    return createNumberFormat(undefined).format(value);
  }
};

const formatLocaleCache = new Map<string, ReturnType<typeof formatLocale>>();

const getLocaleGrouping = (culture: string): number[] => {
  try {
    const integerFormat = createNumberFormat(culture, { useGrouping: true });
    const sampleParts = integerFormat.formatToParts(123456789);
    const widths = sampleParts
      .filter(part => part.type === 'integer')
      .map(part => part.value.length)
      .reverse();

    if (widths.length < 2) {
      return [];
    }

    const primary = widths[0];
    const secondary = widths.find(width => width !== primary);
    return secondary === undefined ? [primary] : [primary, secondary];
  } catch {
    return [3];
  }
};

const getD3FormatLocale = (culture: string): ReturnType<typeof formatLocale> | undefined => {
  try {
    const integerFormat = createNumberFormat(culture, { useGrouping: true });
    const sampleParts = integerFormat.formatToParts(123456789.5);
    const decimal = sampleParts.find(part => part.type === 'decimal')?.value ?? '.';
    const thousands = sampleParts.find(part => part.type === 'group')?.value ?? ',';
    const minus = sampleParts.find(part => part.type === 'minusSign')?.value;

    const cacheKey = culture;

    if (formatLocaleCache.has(cacheKey)) {
      return formatLocaleCache.get(cacheKey);
    }

    const locale = formatLocale({
      decimal,
      thousands,
      grouping: [],
      numerals: Array.from({ length: 10 }, (_, digit) =>
        integerFormat.formatToParts(digit)
          .filter(part => part.type === 'integer')
          .map(part => part.value)
          .join(''),
      ),
      currency: ['$',''],
      minus,
    });

    formatLocaleCache.set(cacheKey, locale);
    return locale;
  } catch {
    return undefined;
  }
};

/** Formats a number using a culture-aware compact Intl representation. */
export const formatCompactAxisNumber = (value: number, culture: string | undefined): string => {
  if (value !== 0 && Math.abs(value) < 1) {
     return createNumberFormat(culture || undefined, { maximumSignificantDigits: 2 }).format(value);
   }
  return createNumberFormat(culture || undefined, {
    maximumFractionDigits: Math.abs(value) >= 1000 ? 1 : 2,
    notation: Math.abs(value) >= 1000 ? 'compact' : 'standard',
  }).format(value);
};

const groupLocaleInteger = (
  integer: string,
  grouping: number[],
  thousands: string,
): string => {
  if (grouping.length === 0 || integer.length <= grouping[0]) {
    return integer;
  }

  const groups: string[] = [];
  let remaining = integer;
  let groupIndex = 0;

  while (remaining.length > grouping[groupIndex]) {
    const width = grouping[groupIndex];
    groups.unshift(remaining.slice(-width));
    remaining = remaining.slice(0, -width);
    groupIndex = Math.min(groupIndex + 1, grouping.length - 1);
  }

  groups.unshift(remaining);
  return groups.join(thousands);
};

const findLocaleIntegerRange = (
  formatted: string,
  decimal: string,
  numerals: string[],
): { start: number; end: number } | undefined => {
  const decimalIndex = formatted.indexOf(decimal);
  const integerRegion = decimalIndex >= 0 ? formatted.slice(0, decimalIndex) : formatted;
  let longestStart = -1;
  let longestEnd = -1;

  for (let index = 0; index < integerRegion.length;) {
    const numeralIndex = numerals.findIndex(numeral => integerRegion.startsWith(numeral, index));
    if (numeralIndex < 0) {
      index += 1;
      continue;
    }

    const start = index;
    while (index < integerRegion.length) {
      const numeral = numerals.find(item => integerRegion.startsWith(item, index));
      if (!numeral) {
        break;
      }
      index += numeral.length;
    }

    if (index - start > longestEnd - longestStart) {
      longestStart = start;
      longestEnd = index;
    }
  }

  return longestStart >= 0 ? { start: longestStart, end: longestEnd } : undefined;
};

const formatWithLocaleSpecifier = (
  value: number,
  specifier: string,
  culture: string | undefined,
): string | undefined => {
  try {
    const hasGrouping = specifier.includes(',');
    const ungroupedSpecifier = culture ? specifier.replaceAll(',', '') : specifier;
    const locale = culture ? getD3FormatLocale(culture) : undefined;
    const formatted = (locale?.format(ungroupedSpecifier) ?? format(ungroupedSpecifier))(value);

    if (!hasGrouping || !culture) {
      return formatted;
    }

    const integerFormat = createNumberFormat(culture, { useGrouping: true });
    const thousands = integerFormat.formatToParts(123456789)
      .find(part => part.type === 'group')?.value ?? ',';
    const decimal = integerFormat.formatToParts(123456789.5)
      .find(part => part.type === 'decimal')?.value ?? '.';

    const numerals = Array.from({ length: 10 }, (_, digit) =>
      integerFormat.formatToParts(digit)
        .filter(part => part.type === 'integer')
        .map(part => part.value)
        .join(''),
    );
    const integerRange = findLocaleIntegerRange(formatted, decimal, numerals);
    if (!integerRange) {
      return formatted;
    }

    const integer = formatted.slice(integerRange.start, integerRange.end);
    const grouped = groupLocaleInteger(integer, getLocaleGrouping(culture), thousands);
    return formatted.slice(0, integerRange.start) + grouped + formatted.slice(integerRange.end);
  } catch {
    return undefined;
  }
};

export type AxisNumberFallback = 'browser-locale' | 'd3-si';

/** Formats a point label or tooltip value using locale-standard precision. */
export const formatPointNumber = (
  value: number,
  specifier: string | undefined,
  culture: string | undefined,
): string => {
  if (specifier) {
    const formatted = formatWithLocaleSpecifier(value, specifier, culture);
    if (formatted !== undefined) {
      return formatted;
    }
  }

  return formatLocaleNumber(value, culture);
};

/** Formats an axis number using d3 syntax when supplied, with locale-aware fallbacks. */
export const formatAxisNumber = (
  value: number,
  specifier: string | undefined,
  culture: string | undefined,
  fallback: AxisNumberFallback = 'browser-locale',
): string => {
  if (specifier) {
    const formatted = formatWithLocaleSpecifier(value, specifier, culture);
    if (formatted !== undefined) {
      return formatted;
    }
  }

  return culture
    ? formatCompactAxisNumber(value, culture)
    : fallback === 'browser-locale'
      ? formatCompactAxisNumber(value, undefined)
      : defaultYAxisTickFormatter(value);
};

/** Formats Y-axis ticks using locale-aware compact notation or the existing d3 SI behavior. */
export const defaultYAxisTickFormatter = (value: number, culture?: string): string => {
  if (culture) {
    return formatCompactAxisNumber(value, culture);
  }

  const formatter = Math.abs(value) < 1 ? format('.2~g') : formatPrefix('.2~', value);
  const formattedValue = formatter(value);
  return Math.abs(value) >= 1e9 ? formattedValue.replace('G', 'B') : formattedValue;
};

export const parseDimensionNumber = (value: number | string | undefined): number | undefined => {
  if (value === undefined || value === null || value === '') {
    return undefined;
  }
  if (typeof value === 'number') {
    return Number.isFinite(value) ? value : undefined;
  }
  const str = String(value).trim();
  if (str.endsWith('%')) {
    return undefined;
  }
  const parsed = parseFloat(str);
  return Number.isFinite(parsed) ? parsed : undefined;
};

export const resolvePixelDimension = (
  configuredValue: number | string | undefined,
  measuredValue: number | undefined,
  fallback: number,
): number => {
  const direct = parseDimensionNumber(configuredValue);
  if (direct !== undefined) {
    return direct;
  }
  if (measuredValue !== undefined && Number.isFinite(measuredValue) && measuredValue > 0) {
    return measuredValue;
  }
  return fallback;
};

export const parseNumber = (value: number | string | undefined, fallback: number): number => {
  if (value === undefined || value === null || value === '') {
    return fallback;
  }
  if (typeof value === 'number') {
    return Number.isFinite(value) ? value : fallback;
  }
  const parsed = parseFloat(String(value));
  return Number.isFinite(parsed) ? parsed : fallback;
};

export const parseOptionalNumber = (value: number | string | undefined): number | undefined => {
  if (value === undefined || value === null || value === '') {
    return undefined;
  }
  if (typeof value === 'number') {
    return Number.isFinite(value) ? value : undefined;
  }
  const parsed = parseFloat(String(value));
  return Number.isFinite(parsed) ? parsed : undefined;
};

export const escapeHtml = (str: string): string =>
  str.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&#39;');

export const jsonConverter: ValueConverter = {
  toView(value: any): string {
    return JSON.stringify(value);
  },
  fromView(value: unknown): any {
    if (value === null || value === undefined) {
      return value;
    }

    if (typeof value !== 'string') {
      return value;
    }

    return JSON.parse(value);
  },
};

// Matches ISO 8601 date/date-time strings, e.g. "2024-01-15" or "2024-01-15T10:30:00+05:30".
const ISO_8601_DATE_PATTERN = /^\d{4}-\d{2}-\d{2}(T\d{2}:\d{2}:\d{2}(\.\d+)?(Z|[+-]\d{2}:\d{2})?)?$/;

// Matches a bare "YYYY-MM-DD" string, with no time-of-day or zone offset component.
const DATE_ONLY_PATTERN = /^\d{4}-\d{2}-\d{2}$/;

/**
 * Coerces a JSON-deserialized temporal value to `Date` or `number`.
 *
 * When chart data arrives from a JSON source such as a Blazor wrapper,
 * C# `DateTime` and `DateTimeOffset` fields are serialized as ISO 8601 strings
 * (e.g. `"2024-01-15T10:30:00Z"`, `"2024-01-15T10:30:00+05:30"`). This helper
 * converts such strings to a `Date`, converts plain numeric strings to a `number`,
 * and passes `Date`/`number` values through unchanged.
 *
 * A bare `"YYYY-MM-DD"` string is a special case: per the ECMAScript `Date` parsing
 * spec it is read as UTC midnight, unlike every other ISO 8601 shape (a date-time
 * without a zone offset, e.g. `"2024-01-15T00:00:00"`, is read as *local* midnight).
 * Charts render date axes with local `Date` getters (`scaleTime`, `timeFormat`, etc.),
 * so honoring the spec's UTC reading for date-only strings would display the point on
 * the previous calendar day for viewers in a negative UTC-offset time zone. To keep the
 * date policy consistent, date-only strings are parsed as local midnight here too.
 *
 * These charts render continuous (number or date) axes, not categorical ones, so
 * any other string (e.g. a category label like `"Q1"`) is rejected rather than
 * silently turned into an `Invalid Date`, which would otherwise corrupt the axis
 * domain and scale computations without a clear cause.
 */
export const parseDateOrNumber = (v: Date | number | string): Date | number => {
  if (typeof v !== 'string') {
    return v;
  }
  if (DATE_ONLY_PATTERN.test(v)) {
    const [year, month, day] = v.split('-').map(Number);
    return new Date(year, month - 1, day);
  }
  if (ISO_8601_DATE_PATTERN.test(v)) {
    const parsed = new Date(v);
    if (!Number.isNaN(parsed.getTime())) {
      return parsed;
    }
  } else if (v.trim() !== '' && !Number.isNaN(Number(v))) {
    return Number(v);
  }
  throw new TypeError(
    `Invalid x value "${v}": expected a number, a Date, or an ISO 8601 date string (e.g. "2024-01-15T10:30:00Z").`,
  );
};

export const booleanStringConverter = {
  toView(value: boolean): string {
    return value ? 'true' : 'false';
  },
  fromView(value: unknown): boolean {
    if (value === null || value === undefined) return false;
    if (typeof value === 'boolean') return value;

    const normalized = String(value).trim().toLowerCase();
    if (normalized === 'false') return false;
    if (normalized === 'true' || normalized === '') return true;

    return true;
  },
};

type Dict = { [key: string]: any };

export const validateDonutDataArray = (obj: any, objName: string) => {
  if (!Array.isArray(obj)) {
    throw TypeError(`Invalid ${objName}: Expected an array.`);
  }

  (obj as any[]).forEach((item, idx) => {
    if (item === null || typeof item !== 'object' || Array.isArray(item)) {
      throw TypeError(`Invalid ${objName}[${idx}]: Expected an object.`);
    }

    if (typeof item.legend !== 'string') {
      throw TypeError(`Invalid ${objName}[${idx}].legend: Expected a string.`);
    }

    if (typeof item.data !== 'number') {
      throw TypeError(`Invalid ${objName}[${idx}].data: Expected a number.`);
    }
  });
};

export const validateChartPropsArray = (obj: any, objName: string) => {
  if (!Array.isArray(obj)) {
    throw TypeError(`Invalid ${objName}: Expected an array.`);
  }

  obj.forEach((item, idx) => {
    validateChartProps(item, `${objName}[${idx}]`);
  });
};

export const validateChartProps = (obj: any, objName: string) => {
  if (obj === null || typeof obj !== 'object' || Array.isArray(obj)) {
    throw TypeError(`Invalid ${objName}: Expected an object.`);
  }

  if (!Array.isArray(obj.chartData)) {
    throw TypeError(`Invalid ${objName}.chartData: Expected an array.`);
  }

  (obj.chartData as any[]).forEach((item, idx) => {
    if (item === null || typeof item !== 'object' || Array.isArray(item)) {
      throw TypeError(`Invalid ${objName}.chartData[${idx}]: Expected an object.`);
    }

    if (typeof item.legend !== 'string') {
      throw TypeError(`Invalid ${objName}.chartData[${idx}].legend: Expected a string.`);
    }

    if (typeof item.data !== 'number') {
      throw TypeError(`Invalid ${objName}.chartData[${idx}].data: Expected a number.`);
    }
  });
};

export const DataVizPalette = {
  color1: 'qualitative.1',
  color2: 'qualitative.2',
  color3: 'qualitative.3',
  color4: 'qualitative.4',
  color5: 'qualitative.5',
  color6: 'qualitative.6',
  color7: 'qualitative.7',
  color8: 'qualitative.8',
  color9: 'qualitative.9',
  color10: 'qualitative.10',
  color11: 'qualitative.11',
  color12: 'qualitative.12',
  color13: 'qualitative.13',
  color14: 'qualitative.14',
  color15: 'qualitative.15',
  color16: 'qualitative.16',
  color17: 'qualitative.17',
  color18: 'qualitative.18',
  color19: 'qualitative.19',
  color20: 'qualitative.20',
  color21: 'qualitative.21',
  color22: 'qualitative.22',
  color23: 'qualitative.23',
  color24: 'qualitative.24',
  color25: 'qualitative.25',
  color26: 'qualitative.26',
  color27: 'qualitative.27',
  color28: 'qualitative.28',
  color29: 'qualitative.29',
  color30: 'qualitative.30',
  color31: 'qualitative.31',
  color32: 'qualitative.32',
  color33: 'qualitative.33',
  color34: 'qualitative.34',
  color35: 'qualitative.35',
  color36: 'qualitative.36',
  color37: 'qualitative.37',
  color38: 'qualitative.38',
  color39: 'qualitative.39',
  color40: 'qualitative.40',
  info: 'semantic.info',
  disabled: 'semantic.disabled',
  highError: 'semantic.highError',
  error: 'semantic.error',
  warning: 'semantic.warning',
  success: 'semantic.success',
  highSuccess: 'semantic.highSuccess',
};

/**
 * Key: Color code.
 * Value:
 * Index 0 - Default color / Color for light theme,
 * Index 1 - Color for dark theme
 */
type Palette = { [key: string]: string[] };

const QualitativePalette: Palette = {
  '1': ['#637cef'], // [cornflower.tint10],
  '2': ['#e3008c'], // [hotPink.primary],
  '3': ['#2aa0a4'], // [teal.tint20],
  '4': ['#9373c0'], // [orchid.tint10],
  '5': ['#13a10e'], // [lightGreen.primary],
  '6': ['#3a96dd'], // [lightBlue.primary],
  '7': ['#ca5010'], // [pumpkin.primary],
  '8': ['#57811b'], // [lime.shade20],
  '9': ['#b146c2'], // [lilac.primary],
  '10': ['#ae8c00'], // [gold.shade10],
  '11': ['#3c51b4', '#93a4f4'], // [cornflower.shade20, cornflower.tint30],
  '12': ['#ad006a', '#ee5fb7'], // [hotPink.shade20, hotPink.tint30],
  '13': ['#026467', '#4cb4b7'], // [teal.shade20, teal.tint30],
  '14': ['#674c8c', '#a083c9'], // [orchid.shade20, orchid.tint20],
  '15': ['#0e7a0b', '#27ac22'], // [lightGreen.shade20, lightGreen.tint10],
  '16': ['#2c72a8', '#4fa1e1'], // [lightBlue.shade20, lightBlue.tint10],
  '17': ['#9a3d0c', '#d77440'], // [pumpkin.shade20, pumpkin.tint20],
  '18': ['#405f14', '#73aa24'], // [lime.shade30, lime.primary],
  '19': ['#863593', '#c36bd1'], // [lilac.shade20, lilac.tint20],
  '20': ['#6d5700', '#d0b232'], // [gold.shade30, gold.tint20],
  '21': ['#4f6bed'], // [cornflower.primary],
  '22': ['#ea38a6'], // [hotPink.tint20],
  '23': ['#038387'], // [teal.primary],
  '24': ['#8764b8'], // [orchid.primary],
  '25': ['#11910d'], // [lightGreen.shade10],
  '26': ['#3487c7'], // [lightBlue.shade10],
  '27': ['#d06228'], // [pumpkin.tint10],
  '28': ['#689920'], // [lime.shade10],
  '29': ['#ba58c9'], // [lilac.tint10],
  '30': ['#937700', '#c19c00'], // [gold.shade20, gold.primary],
  '31': ['#2c3c85', '#c8d1fa'], // [cornflower.shade30, cornflower.tint40],
  '32': ['#7f004e', '#f7adda'], // [hotPink.shade30, hotPink.tint40],
  '33': ['#02494c', '#9bd9db'], // [teal.shade30, teal.tint40],
  '34': ['#4c3867', '#b29ad4'], // [orchid.shade30, orchid.tint30],
  '35': ['#0b5a08', '#a7e3a5'], // [lightGreen.shade30, lightGreen.tint40],
  '36': ['#20547c', '#83bdeb'], // [lightBlue.shade30, lightBlue.tint30],
  '37': ['#712d09', '#df8e64'], // [pumpkin.shade30, pumpkin.tint30],
  '38': ['#23330b', '#a4cc6c'], // [lime.shade40, lime.tint30],
  '39': ['#63276d', '#cf87da'], // [lilac.shade30, lilac.tint30],
  '40': ['#3a2f00', '#dac157'], // [gold.shade40, gold.tint30],
};

const SemanticPalette: Palette = {
  info: ['#015cda'],
  disabled: ['#dbdbdb', '#4d4d4d'], // [grey[86], grey[30]]
  highError: ['#6e0811', '#cc2635'], // [cranberry.shade30, cranberry.tint10],
  error: ['#c50f1f', '#dc626d'], // [cranberry.primary, cranberry.tint30],
  warning: ['#f7630c', '#f87528'], // [orange.primary, orange.tint10],
  success: ['#107c10', '#54b054'], // [green.primary, green.tint30],
  highSuccess: ['#094509', '#218c21'], // [green.shade30, green.tint10],
};

const Colors: { [key: string]: Palette } = {
  qualitative: QualitativePalette,
  semantic: SemanticPalette,
};

const QUALITATIVE_COLORS = Object.values(QualitativePalette);
const TOKENS = Object.values(DataVizPalette);

const getThemeSpecificColor = (colors: string[], isDarkTheme: boolean): string => {
  if (colors.length === 0) {
    return '';
  }
  const colorIdx = Number(isDarkTheme);
  if (colorIdx < colors.length) {
    return colors[colorIdx];
  }
  return colors[0];
};

export const getNextColor = (index: number, offset: number = 0, isDarkTheme: boolean = false): string => {
  const colors = QUALITATIVE_COLORS[(index + offset) % QUALITATIVE_COLORS.length];
  return getThemeSpecificColor(colors, isDarkTheme);
};

export const getColorFromToken = (token: string, isDarkTheme: boolean = false): string => {
  if (TOKENS.indexOf(token) >= 0) {
    const [paletteName, colorCode] = token.split('.');
    const colors = Colors[paletteName][colorCode];
    return getThemeSpecificColor(colors, isDarkTheme);
  }
  // Handle DataVizPalette key names (e.g., 'color5' -> 'qualitative.5')
  const mappedToken = DataVizPalette[token as keyof typeof DataVizPalette];
  if (mappedToken) {
    return getColorFromToken(mappedToken, isDarkTheme);
  }
  return token;
};

export const getRTL = (rootNode: HTMLElement): boolean => {
  return getDirection(rootNode) === Direction.rtl;
};

export const lightenColor = (color: string, ratio: number): string => {
  const normalized = color.replace('#', '');
  if (normalized.length !== 6) {
    return color;
  }
  const red = parseInt(normalized.slice(0, 2), 16);
  const green = parseInt(normalized.slice(2, 4), 16);
  const blue = parseInt(normalized.slice(4, 6), 16);
  const mix = (channel: number) => Math.round(channel + (255 - channel) * ratio);
  return `rgb(${mix(red)}, ${mix(green)}, ${mix(blue)})`;
};

export const SVG_NAMESPACE_URI = 'http://www.w3.org/2000/svg';

export const wrapText = (text: SVGTextElement, width: number) => {
  if (!text.textContent) {
    return;
  }

  const getMeasuredTextLength = (target: SVGTextContentElement, value: string): number => {
    target.textContent = value;
    const svgLength = target.getComputedTextLength?.() ?? 0;
    if (svgLength > 0) {
      return svgLength;
    }

    const context = document.createElement('canvas').getContext('2d');
    if (!context) {
      return 0;
    }

    const computed = getComputedStyle(text);
    const font = computed.font || `${computed.fontSize || '12px'} ${computed.fontFamily || 'sans-serif'}`;
    context.font = font;
    return context.measureText(value).width;
  };

  const words = text.textContent.split(/\s+/).reverse();
  let word: string | undefined;
  let line: string[] = [];
  let lineNumber = 0;
  const measuredLineHeight = text.getBoundingClientRect().height;
  const computedFontSize = parseFloat(getComputedStyle(text).fontSize || '12');
  const lineHeight = measuredLineHeight > 0 ? measuredLineHeight : computedFontSize * 1.2;
  const y = text.getAttribute('y') || '0';

  text.textContent = null;

  let tspan = document.createElementNS(SVG_NAMESPACE_URI, 'tspan');
  text.appendChild(tspan);
  tspan.setAttribute('x', '0');
  tspan.setAttribute('y', y);
  tspan.setAttribute('dy', `${lineNumber++ * lineHeight}`);

  while ((word = words.pop())) {
    line.push(word);
    const candidate = line.join(' ') + ' ';
    const candidateLength = getMeasuredTextLength(tspan, candidate);
    if (candidateLength > width && line.length > 1) {
      line.pop();
      tspan.textContent = line.join(' ') + ' ';
      line = [word];
      tspan = document.createElementNS(SVG_NAMESPACE_URI, 'tspan');
      text.appendChild(tspan);
      tspan.setAttribute('x', '0');
      tspan.setAttribute('y', y);
      tspan.setAttribute('dy', `${lineNumber++ * lineHeight}`);
      tspan.textContent = word;
    } else {
      tspan.textContent = candidate;
    }
  }
};
