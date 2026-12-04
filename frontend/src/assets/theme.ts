import { definePreset } from '@primevue/themes'
import Aura from '@primevue/themes/aura'

/**
 * PrimeVue theme preset.
 *
 * Rather than accept Aura's defaults and then fight them with overrides, the
 * preset is redefined so PrimeVue's own tokens carry the same palette as
 * `tokens.css`. The result is one palette, used by both the library components
 * and the hand written surfaces.
 */
export const AgendaPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '#eef2ff',
      100: '#e0e7ff',
      200: '#c7d2fe',
      300: '#a5b4fc',
      400: '#818cf8',
      500: '#6366f1',
      600: '#4f46e5',
      700: '#4338ca',
      800: '#3730a3',
      900: '#312e81',
      950: '#1e1b4b',
    },
    colorScheme: {
      dark: {
        primary: {
          color: '{primary.400}',
          contrastColor: '#0a0d1c',
          hoverColor: '{primary.300}',
          activeColor: '{primary.500}',
        },
        highlight: {
          background: 'rgba(129, 140, 248, 0.18)',
          focusBackground: 'rgba(129, 140, 248, 0.28)',
          color: '#f4f6ff',
          focusColor: '#ffffff',
        },
        // Surfaces are tuned to the scene behind the glass so PrimeVue's
        // overlays never look pasted onto the page.
        surface: {
          0: '#ffffff',
          50: '#f4f6ff',
          100: '#dfe3f6',
          200: '#c3c9e8',
          300: '#9aa2cc',
          400: '#6d769f',
          500: '#4e5680',
          600: '#3a4166',
          700: '#2a3050',
          800: '#1a2140',
          900: '#0d1228',
          950: '#070a18',
        },
      },
    },
  },
  components: {
    button: {
      colorScheme: {
        dark: {
          root: {
            primary: {
              color: '#ffffff',
            },
          },
        },
      },
    },
  },
})
