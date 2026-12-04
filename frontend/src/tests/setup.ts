import { config } from '@vue/test-utils'
import { beforeEach, vi } from 'vitest'

/**
 * Shared test environment.
 *
 * PrimeVue components used by the units under test are rendered for real where
 * that is cheap and stubbed where they would pull half the library in. Browser
 * APIs jsdom lacks and that the 3D effects rely on are polyfilled here.
 */

// The tilt composable schedules its transform on the next frame.
if (!globalThis.requestAnimationFrame) {
  globalThis.requestAnimationFrame = ((callback: FrameRequestCallback) =>
    setTimeout(() => callback(performance.now()), 0) as unknown as number) as typeof requestAnimationFrame
  globalThis.cancelAnimationFrame = ((handle: number) =>
    clearTimeout(handle)) as typeof cancelAnimationFrame
}

// PrimeVue's auto-resizing inputs observe their own box.
if (!globalThis.ResizeObserver) {
  globalThis.ResizeObserver = class {
    observe(): void {}
    unobserve(): void {}
    disconnect(): void {}
  } as unknown as typeof ResizeObserver
}

// PrimeVue's overlay components listen for orientation changes.
if (!window.matchMedia) {
  window.matchMedia = ((query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addEventListener: () => {},
    removeEventListener: () => {},
    addListener: () => {},
    removeListener: () => {},
    dispatchEvent: () => false,
  })) as unknown as typeof window.matchMedia
}

// jsdom has no layout engine, so every element reports a zero sized box.
// A fixed box keeps the pointer maths deterministic instead of NaN.
Element.prototype.getBoundingClientRect = function getBoundingClientRect(): DOMRect {
  return {
    x: 0,
    y: 0,
    top: 0,
    left: 0,
    right: 300,
    bottom: 200,
    width: 300,
    height: 200,
    toJSON: () => ({}),
  } as DOMRect
}

config.global.stubs = {
  RouterLink: { template: '<a><slot /></a>' },
  Transition: false,
}

beforeEach(() => {
  localStorage.clear()
  vi.restoreAllMocks()
})
