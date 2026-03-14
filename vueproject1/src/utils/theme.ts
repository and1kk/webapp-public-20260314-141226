import type { AppearanceSettings, ThemeMode } from "../types";

const lightDefaults: AppearanceSettings = {
  mode: "light",
  primaryColor: "#2AABEE",
  accentColor: "#7C63FF",
  backgroundColor: "#DCE9F2",
  sidebarColor: "#FFFFFF",
  chatBackground: "#F4F8FC",
  outgoingBubbleColor: "#D5EFFF",
  incomingBubbleColor: "#FFFFFF",
  textColor: "#1F2A38",
  mutedTextColor: "#60758D",
  fontScale: 1.0,
  radius: 14,
};

const darkDefaults: AppearanceSettings = {
  mode: "dark",
  primaryColor: "#50ABF1",
  accentColor: "#8B63F8",
  backgroundColor: "#0F1722",
  sidebarColor: "#192431",
  chatBackground: "#1A2637",
  outgoingBubbleColor: "#355A8A",
  incomingBubbleColor: "#233144",
  textColor: "#E3ECF8",
  mutedTextColor: "#92A9C6",
  fontScale: 1.0,
  radius: 14,
};

export function getDefaultAppearance(mode: ThemeMode): AppearanceSettings {
  if (mode === "dark") {
    return { ...darkDefaults, mode };
  }

  if (mode === "custom") {
    return { ...lightDefaults, mode };
  }

  return { ...lightDefaults, mode };
}

export function normalizeAppearance(input: AppearanceSettings): AppearanceSettings {
  const fallback = getDefaultAppearance(input.mode ?? "light");
  return {
    mode: input.mode ?? fallback.mode,
    primaryColor: input.primaryColor ?? fallback.primaryColor,
    accentColor: input.accentColor ?? fallback.accentColor,
    backgroundColor: input.backgroundColor ?? fallback.backgroundColor,
    sidebarColor: input.sidebarColor ?? fallback.sidebarColor,
    chatBackground: input.chatBackground ?? fallback.chatBackground,
    outgoingBubbleColor: input.outgoingBubbleColor ?? fallback.outgoingBubbleColor,
    incomingBubbleColor: input.incomingBubbleColor ?? fallback.incomingBubbleColor,
    textColor: input.textColor ?? fallback.textColor,
    mutedTextColor: input.mutedTextColor ?? fallback.mutedTextColor,
    fontScale: input.fontScale ?? fallback.fontScale,
    radius: input.radius ?? fallback.radius,
  };
}

function clamp(value: number, min: number, max: number): number {
  return Math.min(Math.max(value, min), max);
}

function normalizeHex(color: string, fallback: string): string {
  const value = color?.trim().toLowerCase();
  if (!value) return fallback;

  if (/^#[0-9a-f]{6}$/i.test(value)) {
    return value;
  }

  const short = value.match(/^#[0-9a-f]{3}$/i);
  if (!short) return fallback;
  const hex = short[1];
  if (!hex) return fallback;
  return `#${hex[0]}${hex[0]}${hex[1]}${hex[1]}${hex[2]}${hex[2]}`;
}

function hexToRgb(color: string): [number, number, number] {
  const normalized = normalizeHex(color, "#000000");
  return [
    Number.parseInt(normalized.slice(1, 3), 16),
    Number.parseInt(normalized.slice(3, 5), 16),
    Number.parseInt(normalized.slice(5, 7), 16),
  ];
}

function rgbToHex(r: number, g: number, b: number): string {
  return `#${[r, g, b]
    .map((part) => clamp(Math.round(part), 0, 255).toString(16).padStart(2, "0"))
    .join("")}`;
}

function mix(colorA: string, colorB: string, ratio: number): string {
  const mixRatio = clamp(ratio, 0, 1);
  const [ar, ag, ab] = hexToRgb(colorA);
  const [br, bg, bb] = hexToRgb(colorB);
  return rgbToHex(
    ar + (br - ar) * mixRatio,
    ag + (bg - ag) * mixRatio,
    ab + (bb - ab) * mixRatio,
  );
}

function luminance(color: string): number {
  const [rRaw, gRaw, bRaw] = hexToRgb(color);
  const linearize = (raw: number) => {
    const value = raw / 255;
    return value <= 0.03928 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
  };
  const r = linearize(rRaw);
  const g = linearize(gRaw);
  const b = linearize(bRaw);
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function contrastRatio(foreground: string, background: string): number {
  const foregroundLum = luminance(foreground);
  const backgroundLum = luminance(background);
  const light = Math.max(foregroundLum, backgroundLum);
  const dark = Math.min(foregroundLum, backgroundLum);
  return (light + 0.05) / (dark + 0.05);
}

function ensureContrast(
  foreground: string,
  background: string,
  minRatio: number,
  darkTarget = "#0f1722",
  lightTarget = "#f8fbff",
): string {
  const fg = normalizeHex(foreground, darkTarget);
  const bg = normalizeHex(background, "#ffffff");

  if (contrastRatio(fg, bg) >= minRatio) {
    return fg;
  }

  const darkRatio = contrastRatio(darkTarget, bg);
  const lightRatio = contrastRatio(lightTarget, bg);
  const candidate = darkRatio >= lightRatio ? darkTarget : lightTarget;

  if (contrastRatio(candidate, bg) >= minRatio) {
    return candidate;
  }

  for (let step = 1; step <= 12; step += 1) {
    const ratio = step / 12;
    const blended = mix(fg, candidate, ratio);
    if (contrastRatio(blended, bg) >= minRatio) {
      return blended;
    }
  }

  return candidate;
}

function pickReadableOnColor(background: string): string {
  const light = "#f8fbff";
  const dark = "#0f1722";
  return contrastRatio(light, background) >= contrastRatio(dark, background) ? light : dark;
}

function isDarkColor(color: string): boolean {
  return luminance(color) < 0.42;
}

export function applyAppearanceToDom(theme: ThemeMode, appearance: AppearanceSettings) {
  const root = document.documentElement;
  const normalized = normalizeAppearance(appearance);
  const fallback = getDefaultAppearance(theme);

  const primaryColor = normalizeHex(normalized.primaryColor, fallback.primaryColor);
  const accentColor = normalizeHex(normalized.accentColor, fallback.accentColor);
  const appBg = normalizeHex(normalized.backgroundColor, fallback.backgroundColor);
  const sidebarBg = normalizeHex(normalized.sidebarColor, fallback.sidebarColor);
  const chatBg = normalizeHex(normalized.chatBackground, fallback.chatBackground);
  const bubbleOut = normalizeHex(normalized.outgoingBubbleColor, fallback.outgoingBubbleColor);
  const bubbleIn = normalizeHex(normalized.incomingBubbleColor, fallback.incomingBubbleColor);

  const isDarkUi = theme === "dark" || (theme === "custom" && isDarkColor(appBg));
  root.dataset.theme = isDarkUi ? "dark" : "light";
  root.dataset.themeMode = theme;

  const surfaceColor = sidebarBg;
  const surface2 = isDarkUi ? mix(sidebarBg, "#0b111a", 0.33) : mix(sidebarBg, "#eaf1f8", 0.58);
  const lineColor = isDarkUi ? mix(sidebarBg, "#d6e1ef", 0.18) : mix(sidebarBg, "#243245", 0.14);

  const textColor = ensureContrast(
    normalized.textColor,
    surfaceColor,
    4.5,
    "#122033",
    "#ebf3ff",
  );
  const mutedColor = ensureContrast(
    normalized.mutedTextColor,
    surfaceColor,
    3.2,
    "#384f66",
    "#9eb6d2",
  );
  const bubbleInText = ensureContrast(textColor, bubbleIn, 4.5, "#122033", "#f1f6ff");
  const bubbleOutText = ensureContrast(textColor, bubbleOut, 4.5, "#10233d", "#f2f8ff");

  root.style.setProperty("--primary-color", primaryColor);
  root.style.setProperty("--accent-color", accentColor);
  root.style.setProperty("--app-bg", appBg);
  root.style.setProperty("--sidebar-bg", sidebarBg);
  root.style.setProperty("--chat-bg", chatBg);
  root.style.setProperty("--surface-color", surfaceColor);
  root.style.setProperty("--surface-2", surface2);
  root.style.setProperty("--line-color", lineColor);
  root.style.setProperty("--bubble-out", bubbleOut);
  root.style.setProperty("--bubble-in", bubbleIn);
  root.style.setProperty("--bubble-in-text", bubbleInText);
  root.style.setProperty("--bubble-out-text", bubbleOutText);
  root.style.setProperty("--text-color", textColor);
  root.style.setProperty("--muted-color", mutedColor);
  root.style.setProperty("--primary-contrast", pickReadableOnColor(primaryColor));
  root.style.setProperty("--accent-contrast", pickReadableOnColor(accentColor));
  root.style.setProperty("--font-scale", String(clamp(normalized.fontScale, 0.85, 1.35)));
  root.style.setProperty("--radius", `${Math.round(clamp(normalized.radius, 6, 28))}px`);
}
