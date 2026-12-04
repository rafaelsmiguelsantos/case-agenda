import { onBeforeUnmount, ref, type Ref } from 'vue'

export interface TiltOptions {
  /** Maximum rotation in degrees on each axis. */
  maxAngle?: number
  /**
   * How strongly the surface reads as lifted towards the viewer, in the same
   * arbitrary units the old `translateZ` distance used.
   */
  lift?: number
  /** Disables the effect, e.g. while a card is flipped. */
  disabled?: () => boolean
}

/**
 * Turns pointer position over an element into a 3D rotation around its centre,
 * which is what gives the cards their sense of depth.
 *
 * The transform is written to a reactive style object instead of straight to
 * the DOM, so the component stays declarative and the effect is testable.
 * Pointer coordinates are read from the event, never from a layout query, so
 * there is no forced reflow while the pointer moves.
 *
 * The plate is frozen between `pointerdown` and `pointerup`. A click is only
 * delivered when press and release land on the same element, so a plate that
 * keeps moving while the button is held swallows clicks on everything it
 * carries: the release lands on whatever slid under the cursor instead.
 */
export function useTilt(options: TiltOptions = {}) {
  const { maxAngle = 7, lift = 14, disabled } = options

  const isHovered = ref(false)
  /** True from pointerdown until the press ends; freezes the plate. */
  const isPressed = ref(false)
  const style = ref<Record<string, string>>({})
  /** Pointer position inside the element, 0..1 on each axis. Drives the sheen. */
  const pointer = ref({ x: 0.5, y: 0.5 })

  let frame = 0

  function transformFor(x: number, y: number, hovered: boolean): Record<string, string> {
    const rotateY = (x - 0.5) * 2 * maxAngle
    const rotateX = -(y - 0.5) * 2 * maxAngle

    return {
      transform:
        `perspective(var(--stage-perspective)) ` +
        `rotateX(${rotateX.toFixed(2)}deg) rotateY(${rotateY.toFixed(2)}deg) ` +
        // The lift is a scale, not a `translateZ`. A plate pushed along Z under
        // an ancestor `perspective` is painted away from its layout box, and
        // the browser then hit tests everything it carries at the wrong place:
        // buttons on the plate stop answering the mouse entirely. A scale of
        // the same magnitude reads as the same lift and keeps the two in step.
        `scale(${(1 + lift / 600).toFixed(4)})`,
      // While the pointer is over the plate the transform follows it frame by
      // frame, so animating it as well would leave the plate still travelling
      // when the click is released. Dropping `transform` from the transition
      // list leaves the depth and border transitions alone, and the return to
      // rest gets its glide back from the stylesheet.
      transitionProperty: hovered ? 'box-shadow, border-color' : '',
    }
  }

  function reset(): void {
    isHovered.value = false
    isPressed.value = false
    pointer.value = { x: 0.5, y: 0.5 }
    style.value = {
      transform: 'perspective(var(--stage-perspective)) rotateX(0deg) rotateY(0deg) scale(1)',
      transitionProperty: '',
    }
  }

  function onPointerMove(event: PointerEvent): void {
    if (disabled?.() || isPressed.value) return

    const target = event.currentTarget as HTMLElement | null
    if (!target) return

    const bounds = target.getBoundingClientRect()
    const x = (event.clientX - bounds.left) / bounds.width
    const y = (event.clientY - bounds.top) / bounds.height

    if (frame) cancelAnimationFrame(frame)

    frame = requestAnimationFrame(() => {
      pointer.value = { x, y }
      isHovered.value = true
      style.value = transformFor(x, y, true)
    })
  }

  /** Freezes the plate for the whole press, so press and release agree. */
  function onPointerDown(): void {
    if (disabled?.()) return

    if (frame) cancelAnimationFrame(frame)
    frame = 0
    isPressed.value = true
  }

  function onPointerUp(): void {
    isPressed.value = false
  }

  function onPointerLeave(): void {
    if (frame) cancelAnimationFrame(frame)
    frame = 0
    reset()
  }

  onBeforeUnmount(() => {
    if (frame) cancelAnimationFrame(frame)
  })

  reset()

  return {
    isHovered: isHovered as Ref<boolean>,
    isPressed: isPressed as Ref<boolean>,
    pointer,
    style,
    onPointerMove,
    onPointerDown,
    onPointerUp,
    onPointerLeave,
  }
}
