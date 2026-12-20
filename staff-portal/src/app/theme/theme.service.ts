import { DOCUMENT } from '@angular/common';
import { computed, effect, inject, Injectable, signal } from '@angular/core';

export type ThemeMode = 'light' | 'dark' | 'system';
export type ColorKey =
  | 'background'
  | 'foreground'
  | 'primary'
  | 'secondary'
  | 'accent'
  | 'surface'
  | 'muted'
  | 'border'
  | 'success'
  | 'sidebarBackground'
  | 'sidebarForeground';
export type ThemeColors = Record<ColorKey, string>;

export interface ColorScheme {
  id: string;
  name: string;
  light: ThemeColors;
  dark: ThemeColors;
}

const TEXT_CONTRAST_THRESHOLD = 4.5;
const BORDER_CONTRAST_THRESHOLD = 1.5;

function luminance(color: string): number {
  const channels = [1, 3, 5].map((index) => {
    const channel = Number.parseInt(color.slice(index, index + 2), 16) / 255;
    return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * channels[0] + 0.7152 * channels[1] + 0.0722 * channels[2];
}

function contrastRatio(first: string, second: string): number {
  const [lighter, darker] = [luminance(first), luminance(second)].sort((a, b) => b - a);
  return (lighter + 0.05) / (darker + 0.05);
}

function blendColors(first: string, second: string, amount: number): string {
  const channels = [1, 3, 5].map((index) => {
    const start = Number.parseInt(first.slice(index, index + 2), 16);
    const end = Number.parseInt(second.slice(index, index + 2), 16);
    return Math.round(start + (end - start) * amount).toString(16).padStart(2, '0');
  });
  return `#${channels.join('')}`;
}

function minimumContrast(color: string, backgrounds: string[]): number {
  return Math.min(...backgrounds.map((background) => contrastRatio(color, background)));
}

function ensureContrast(color: string, backgrounds: string[], threshold: number): string {
  if (minimumContrast(color, backgrounds) >= threshold) return color;

  // Keep the chosen hue while adjusting only as much as needed for legible text.
  const candidates = ['#000000', '#ffffff']
    .filter((target) => minimumContrast(target, backgrounds) >= threshold)
    .map((target) => {
      let lower = 0;
      let upper = 1;
      for (let attempt = 0; attempt < 24; attempt++) {
        const midpoint = (lower + upper) / 2;
        if (minimumContrast(blendColors(color, target, midpoint), backgrounds) >= threshold) {
          upper = midpoint;
        } else {
          lower = midpoint;
        }
      }
      return { color: blendColors(color, target, upper), amount: upper };
    });

  if (candidates.length > 0) {
    return candidates.reduce((best, candidate) =>
      candidate.amount < best.amount ? candidate : best,
    ).color;
  }

  let bestColor = color;
  let bestRatio = minimumContrast(color, backgrounds);
  for (const target of ['#000000', '#ffffff']) {
    for (let step = 1; step <= 100; step++) {
      const candidate = blendColors(color, target, step / 100);
      const ratio = minimumContrast(candidate, backgrounds);
      if (ratio > bestRatio) {
        bestColor = candidate;
        bestRatio = ratio;
      }
    }
  }
  return bestColor;
}

function contrastingTextColor(background: string): string {
  return contrastRatio('#ffffff', background) >= contrastRatio('#000000', background)
    ? '#ffffff'
    : '#000000';
}

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly storageKey = 'credora-theme-preferences';
  private readonly systemDark = signal(false);

  readonly appearanceOpen = signal(false);
  readonly schemes: ColorScheme[] = [
    {
      id: 'forest',
      name: 'Forest',
      light: {
        background: '#f4f7f5', foreground: '#17231f', primary: '#174c3b',
        secondary: '#e1ad38', accent: '#d9eee5', surface: '#ffffff',
        muted: '#718178', border: '#dde6e1', success: '#17805d',
        sidebarBackground: '#174c3b', sidebarForeground: '#ffffff',
      },
      dark: {
        background: '#111b17', foreground: '#edf4f0', primary: '#4c9a78',
        secondary: '#e1ad38', accent: '#244235', surface: '#1a2821',
        muted: '#a0b2a8', border: '#31453a', success: '#62c99b',
        sidebarBackground: '#0c1712', sidebarForeground: '#edf4f0',
      },
    },
    {
      id: 'ocean',
      name: 'Ocean',
      light: {
        background: '#f2f6f9', foreground: '#182631', primary: '#176481',
        secondary: '#e5a84b', accent: '#d9edf3', surface: '#ffffff',
        muted: '#6f838e', border: '#dce6eb', success: '#23806b',
        sidebarBackground: '#176481', sidebarForeground: '#ffffff',
      },
      dark: {
        background: '#111a20', foreground: '#edf4f6', primary: '#55a9c5',
        secondary: '#e5a84b', accent: '#203d49', surface: '#1b2931',
        muted: '#a1b5be', border: '#334852', success: '#62c6a9',
        sidebarBackground: '#101a20', sidebarForeground: '#edf4f6',
      },
    },
    {
      id: 'plum',
      name: 'Plum',
      light: {
        background: '#f7f4f8', foreground: '#28212d', primary: '#70447c',
        secondary: '#d99b58', accent: '#eee1f1', surface: '#ffffff',
        muted: '#817687', border: '#e7dfea', success: '#38836a',
        sidebarBackground: '#70447c', sidebarForeground: '#ffffff',
      },
      dark: {
        background: '#1b171e', foreground: '#f3edf5', primary: '#bc83c7',
        secondary: '#d99b58', accent: '#39283f', surface: '#28222d',
        muted: '#b5a8bb', border: '#453a4a', success: '#6ec6a3',
        sidebarBackground: '#1b151e', sidebarForeground: '#f3edf5',
      },
    },
    {
      id: 'slate',
      name: 'Slate',
      light: {
        background: '#f3f5f7', foreground: '#1d2732', primary: '#40566f',
        secondary: '#c68e4d', accent: '#e1e8ef', surface: '#ffffff',
        muted: '#74808c', border: '#dfe4e9', success: '#328166',
        sidebarBackground: '#40566f', sidebarForeground: '#ffffff',
      },
      dark: {
        background: '#151a20', foreground: '#eef1f4', primary: '#8eaccb',
        secondary: '#d5a469', accent: '#293440', surface: '#202830',
        muted: '#a5b0ba', border: '#39434d', success: '#6fc19e',
        sidebarBackground: '#141a20', sidebarForeground: '#eef1f4',
      },
    },
    {
      id: 'ember',
      name: 'Ember',
      light: {
        background: '#faf5f2', foreground: '#2c211d', primary: '#9f4528',
        secondary: '#e1a542', accent: '#f3e1d6', surface: '#ffffff',
        muted: '#81736c', border: '#eadfd9', success: '#21805d',
        sidebarBackground: '#78331f', sidebarForeground: '#ffffff',
      },
      dark: {
        background: '#1c1512', foreground: '#f5eee9', primary: '#e38b63',
        secondary: '#edbd5b', accent: '#483126', surface: '#2a211c',
        muted: '#bcaaa0', border: '#4a3b33', success: '#69c893',
        sidebarBackground: '#17110e', sidebarForeground: '#f5eee9',
      },
    },
    {
      id: 'rose',
      name: 'Rose',
      light: {
        background: '#f8f3f5', foreground: '#2c2026', primary: '#8e3f62',
        secondary: '#cf9a4f', accent: '#f2e1e9', surface: '#ffffff',
        muted: '#80717a', border: '#eadfe4', success: '#287c5b',
        sidebarBackground: '#71324e', sidebarForeground: '#ffffff',
      },
      dark: {
        background: '#1b1519', foreground: '#f4edf1', primary: '#d58aaa',
        secondary: '#ddb36e', accent: '#432b37', surface: '#292128',
        muted: '#b8a7b0', border: '#493943', success: '#69c69a',
        sidebarBackground: '#171116', sidebarForeground: '#f4edf1',
      },
    },
  ];

  readonly colorLabels: { key: ColorKey; label: string }[] = [
    { key: 'background', label: 'Background' },
    { key: 'foreground', label: 'Foreground' },
    { key: 'primary', label: 'Primary' },
    { key: 'secondary', label: 'Secondary' },
    { key: 'accent', label: 'Accent' },
    { key: 'surface', label: 'Surface' },
    { key: 'muted', label: 'Muted text' },
    { key: 'border', label: 'Borders' },
    { key: 'success', label: 'Success' },
    { key: 'sidebarBackground', label: 'Sidebar background' },
    { key: 'sidebarForeground', label: 'Sidebar foreground' },
  ];

  readonly mode = signal<ThemeMode>('system');
  readonly selectedScheme = signal('forest');
  private readonly customColors = signal<Partial<ThemeColors>>({});
  readonly isDark = computed(
    () => this.mode() === 'dark' || (this.mode() === 'system' && this.systemDark()),
  );
  readonly colors = computed(() => {
    const scheme = this.schemes.find((item) => item.id === this.selectedScheme()) ?? this.schemes[0];
    const base = { ...(this.isDark() ? scheme.dark : scheme.light), ...this.customColors() };
    const contentBackgrounds = [base.background, base.surface, base.accent];
    return {
      ...base,
      foreground: ensureContrast(base.foreground, contentBackgrounds, TEXT_CONTRAST_THRESHOLD),
      muted: ensureContrast(base.muted, contentBackgrounds, TEXT_CONTRAST_THRESHOLD),
      primary: ensureContrast(base.primary, contentBackgrounds, TEXT_CONTRAST_THRESHOLD),
      secondary: ensureContrast(base.secondary, contentBackgrounds, TEXT_CONTRAST_THRESHOLD),
      success: ensureContrast(base.success, contentBackgrounds, TEXT_CONTRAST_THRESHOLD),
      border: ensureContrast(
        base.border,
        [base.background, base.surface, base.sidebarBackground],
        BORDER_CONTRAST_THRESHOLD,
      ),
      sidebarForeground: ensureContrast(base.sidebarForeground, [base.sidebarBackground], TEXT_CONTRAST_THRESHOLD),
    };
  });

  constructor() {
    this.restorePreferences();

    const mediaQuery = this.document.defaultView?.matchMedia('(prefers-color-scheme: dark)');
    if (mediaQuery) {
      this.systemDark.set(mediaQuery.matches);
      mediaQuery.addEventListener('change', (event) => this.systemDark.set(event.matches));
    }

    effect(() => {
      const currentColors = this.colors();
      const root = this.document.documentElement;
      root.dataset['theme'] = this.isDark() ? 'dark' : 'light';
      root.style.colorScheme = this.isDark() ? 'dark' : 'light';

      for (const [key, value] of Object.entries(currentColors)) {
        const cssKey = key.replace(/[A-Z]/g, (letter) => `-${letter.toLowerCase()}`);
        root.style.setProperty(`--credora-${cssKey}`, value);
      }
      root.style.setProperty('--credora-primary-foreground', contrastingTextColor(currentColors.primary));
      root.style.setProperty('--credora-secondary-foreground', contrastingTextColor(currentColors.secondary));
      root.style.setProperty('--credora-success-foreground', contrastingTextColor(currentColors.success));

      try {
        this.document.defaultView?.localStorage.setItem(
          this.storageKey,
          JSON.stringify({
            mode: this.mode(),
            scheme: this.selectedScheme(),
            customColors: this.customColors(),
          }),
        );
      } catch (error) {
        console.warn('Could not save theme preferences.', error);
      }
    });
  }

  openAppearance(): void {
    this.appearanceOpen.set(true);
    queueMicrotask(() => this.document.getElementById('appearance-close')?.focus());
  }

  closeAppearance(): void {
    this.appearanceOpen.set(false);
    queueMicrotask(() => this.document.getElementById('appearance-trigger')?.focus());
  }

  setMode(mode: ThemeMode): void {
    this.mode.set(mode);
  }

  selectScheme(id: string): void {
    this.selectedScheme.set(id);
    this.customColors.set({});
  }

  updateColor(key: ColorKey, value: string): void {
    this.customColors.update((current) => ({ ...current, [key]: value }));
  }

  resetColors(): void {
    this.customColors.set({});
  }

  private restorePreferences(): void {
    try {
      const saved = this.document.defaultView?.localStorage.getItem(this.storageKey);
      if (!saved) return;

      const preferences: unknown = JSON.parse(saved);
      if (typeof preferences !== 'object' || preferences === null) return;

      const stored = preferences as {
        mode?: unknown;
        scheme?: unknown;
        customColors?: unknown;
      };
      if (stored.mode === 'light' || stored.mode === 'dark' || stored.mode === 'system') {
        this.mode.set(stored.mode);
      }
      if (
        typeof stored.scheme === 'string' &&
        this.schemes.some((scheme) => scheme.id === stored.scheme)
      ) {
        this.selectedScheme.set(stored.scheme);
      }
      if (typeof stored.customColors === 'object' && stored.customColors !== null) {
        const validColors: Partial<ThemeColors> = {};
        for (const { key } of this.colorLabels) {
          const value = (stored.customColors as Record<string, unknown>)[key];
          if (typeof value === 'string' && /^#[0-9a-f]{6}$/i.test(value)) {
            validColors[key] = value;
          }
        }
        this.customColors.set(validColors);
      }
    } catch (error) {
      console.warn('Could not restore theme preferences.', error);
    }
  }
}
