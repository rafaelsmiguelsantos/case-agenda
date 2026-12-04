import { beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import TiltCard from './TiltCard.vue'
import tiltCardSource from './TiltCard.vue?raw'

/**
 * The plate must never move while a button it carries is being pressed.
 *
 * A browser only delivers a `click` when press and release land on the same
 * element. A plate that keeps tilting under the cursor therefore swallows the
 * click: the release lands on whatever slid into that spot, and the event is
 * raised on the common ancestor instead of the button. That is a regression
 * that no amount of unit testing the view would catch, so it is pinned here.
 */
beforeEach(() => {
  // Run the scheduled frame at once, so the assertions do not race a real one.
  vi.stubGlobal('requestAnimationFrame', (callback: FrameRequestCallback) => {
    callback(0)
    return 1
  })
  vi.stubGlobal('cancelAnimationFrame', () => {})
})

function nextFrame(): Promise<void> {
  return Promise.resolve()
}

function pointerAt(x: number, y: number): MouseEvent {
  // jsdom has no PointerEvent; a MouseEvent carries the coordinates we read.
  return new MouseEvent('pointermove', { clientX: x, clientY: y, bubbles: true })
}

describe('TiltCard', () => {
  it('tilts towards the pointer', async () => {
    const wrapper = mount(TiltCard, { slots: { default: '<button>Sign in</button>' } })

    await wrapper.element.dispatchEvent(pointerAt(300, 200))
    await nextFrame()
    await wrapper.vm.$nextTick()

    expect(wrapper.attributes('style')).toContain('rotate')
    expect(wrapper.attributes('style')).not.toContain('rotateX(0deg) rotateY(0deg)')
  })

  it('freezes while the pointer is down, so a click is not stolen', async () => {
    const wrapper = mount(TiltCard, { slots: { default: '<button>Sign in</button>' } })

    await wrapper.element.dispatchEvent(pointerAt(60, 40))
    await nextFrame()
    await wrapper.vm.$nextTick()
    const atPress = wrapper.attributes('style')

    await wrapper.trigger('pointerdown')
    // The hand always moves a little between pressing and releasing.
    await wrapper.element.dispatchEvent(pointerAt(290, 190))
    await nextFrame()
    await wrapper.vm.$nextTick()

    expect(wrapper.attributes('style')).toBe(atPress)
  })

  it('follows the pointer again once the press ends', async () => {
    const wrapper = mount(TiltCard, { slots: { default: '<button>Sign in</button>' } })

    await wrapper.trigger('pointerdown')
    await wrapper.trigger('pointerup')
    await wrapper.element.dispatchEvent(pointerAt(290, 190))
    await nextFrame()
    await wrapper.vm.$nextTick()

    expect(wrapper.attributes('style')).toContain('rotate')
  })

  it('does not animate the transform while the pointer is over it', async () => {
    const wrapper = mount(TiltCard, { slots: { default: '<button>Sign in</button>' } })

    await wrapper.element.dispatchEvent(pointerAt(200, 120))
    await nextFrame()
    await wrapper.vm.$nextTick()

    // An animating transform is still travelling when the click is released.
    expect(wrapper.attributes('style')).toContain('transition-property: box-shadow, border-color')
  })

  it('delivers the click to a button it carries', async () => {
    const onClick = vi.fn()
    const wrapper = mount(TiltCard, { slots: { default: '<button type="button">Sign in</button>' } })
    wrapper.find('button').element.addEventListener('click', onClick)

    await wrapper.element.dispatchEvent(pointerAt(150, 100))
    await nextFrame()
    await wrapper.trigger('pointerdown')
    await wrapper.find('button').trigger('click')
    await wrapper.trigger('pointerup')

    expect(onClick).toHaveBeenCalledTimes(1)
  })

  it('ignores the pointer entirely when static', async () => {
    const wrapper = mount(TiltCard, {
      props: { static: true },
      slots: { default: '<button>Sign in</button>' },
    })

    await wrapper.element.dispatchEvent(pointerAt(290, 190))
    await nextFrame()
    await wrapper.vm.$nextTick()

    expect(wrapper.attributes('style')).toBeUndefined()
  })

  /*
    jsdom has no layout engine and no hit testing, so the failure this guards
    against cannot be reproduced here: under the stage's perspective a wrapper
    pushed towards the viewer is painted away from its layout box, and the
    browser then delivers a press and its release to different elements, so a
    button inside it never sees a click. What a unit test can do is pin the
    rule that was violated.
  */
  it('keeps the wrapper that holds the controls off its own Z plane', () => {
    const block = tiltCardSource.slice(tiltCardSource.indexOf('.tilt-card__content {'))
    const declarations = block.slice(0, block.indexOf('}')).replace(/\/\*[\s\S]*?\*\//g, '')

    expect(declarations).not.toMatch(/translateZ/)
  })
})
