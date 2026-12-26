import { useTheme } from '../../context/ThemeContext';

/**
 * Chart colors. The categorical slots are the validated reference palette, used in this fixed order
 * (never cycled): adjacent slots stay distinguishable under color-vision deficiency in both modes.
 * Re-run the palette validator before changing them. Text never uses these; it keeps the text colors.
 */
const LIGHT = {
  series: ['#2a78d6', '#eb6834', '#1baf7a', '#eda100', '#e87ba4', '#008300', '#6250d6', '#e34948'],
  /** Folded "other" categories and empty charts. */
  neutral: '#a8a29e',
  /** Card surface behind charts; used for the 2px ring around markers. */
  surface: '#fbfbfa',
  grid: '#e7e5e4',
  axisText: '#78716b',
  /** Direct labels next to marks (text color, never the series color). */
  labelText: '#44403c',
};

const DARK: typeof LIGHT = {
  series: ['#3987e5', '#d95926', '#199e70', '#c98500', '#d55181', '#0ca30c', '#9085e9', '#e66767'],
  neutral: '#666666',
  surface: '#121212',
  grid: '#333333',
  axisText: '#8c8c8c',
  labelText: '#cccccc',
};

export type ChartColors = typeof LIGHT;

export function useChartColors(): ChartColors {
  const { isDark } = useTheme();
  return isDark ? DARK : LIGHT;
}
