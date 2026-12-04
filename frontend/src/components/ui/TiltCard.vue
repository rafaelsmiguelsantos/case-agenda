<script setup lang="ts">
import { computed } from 'vue'
import { useTilt } from '@/composables/useTilt'

/**
 * The building block of the 3D interface: a glass plate that rotates towards
 * the pointer and carries a specular highlight that follows it. Everything
 * visual lives here so the feature components stay about data.
 */
const props = withDefaults(
  defineProps<{
    /** Rotation limit in degrees; small values read as solid, large as floaty. */
    maxAngle?: number
    /** How far the plate lifts towards the viewer on hover, in pixels. */
    lift?: number
    /** Turns the plate into a z-plane with no reaction to the pointer. */
    static?: boolean
    /** Adds the brand glow, for the plate that owns the screen. */
    featured?: boolean
    padding?: 'none' | 'sm' | 'md' | 'lg'
    as?: string
  }>(),
  {
    maxAngle: 6,
    lift: 12,
    static: false,
    featured: false,
    padding: 'md',
    as: 'article',
  },
)

const { isHovered, pointer, style, onPointerMove, onPointerDown, onPointerUp, onPointerLeave } =
  useTilt({
    maxAngle: props.maxAngle,
    lift: props.lift,
    disabled: () => props.static,
  })

const sheenStyle = computed(() => ({
  opacity: isHovered.value ? '1' : '0',
  background:
    `radial-gradient(420px circle at ${(pointer.value.x * 100).toFixed(1)}% ` +
    `${(pointer.value.y * 100).toFixed(1)}%, rgba(255,255,255,0.16), transparent 62%)`,
}))
</script>

<template>
  <component
    :is="as"
    class="tilt-card glass is-3d"
    :class="[`p-${padding}`, { 'is-featured': featured, 'is-static': static }]"
    :style="static ? undefined : style"
    @pointermove="onPointerMove"
    @pointerdown="onPointerDown"
    @pointerup="onPointerUp"
    @pointercancel="onPointerUp"
    @pointerleave="onPointerLeave"
  >
    <span v-if="!static" class="tilt-card__sheen" :style="sheenStyle" aria-hidden="true" />
    <div class="tilt-card__content">
      <slot />
    </div>
  </component>
</template>

<style scoped>
.tilt-card {
  transition:
    transform var(--t-base) var(--ease-out-soft),
    box-shadow var(--t-base) var(--ease-out-soft),
    border-color var(--t-base) var(--ease-out-soft);
}

.tilt-card:not(.is-static):hover {
  border-color: var(--surface-border-strong);
  box-shadow: var(--depth-4);
}

.tilt-card.is-featured {
  box-shadow: var(--depth-3), var(--glow-brand);
}

.tilt-card__sheen {
  position: absolute;
  inset: 0;
  border-radius: inherit;
  transition: opacity var(--t-base) var(--ease-out-soft);
  pointer-events: none;
  mix-blend-mode: soft-light;
}

/* The content floats slightly in front of the plate, which is what makes the
   parallax visible when the plate rotates. */
.tilt-card__content {
  position: relative;
  /*
    No `translateZ` here, deliberately. Under the stage's perspective a child
    pushed towards the viewer is painted away from its layout box, and Chrome
    then hit tests controls inside it at the wrong place: a press and its
    release land on different elements, so the click never reaches the button.
    Depth below this wrapper is fine, which is why `preserve-3d` stays -- it is
    the wrapper holding the controls that must not sit on its own Z plane.
  */
  transform-style: preserve-3d;
}

.p-none .tilt-card__content {
  padding: 0;
}
.p-sm .tilt-card__content {
  padding: 0.875rem 1rem;
}
.p-md .tilt-card__content {
  padding: 1.25rem 1.4rem;
}
.p-lg .tilt-card__content {
  padding: 1.9rem 2rem;
}
</style>
