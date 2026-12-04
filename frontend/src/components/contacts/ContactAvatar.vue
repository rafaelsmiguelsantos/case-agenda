<script setup lang="ts">
import { computed } from 'vue'
import type { ContactCategory } from '@/types/contact'

/**
 * Initials on a coloured disc. The hue is derived from the contact id so the
 * same person always gets the same colour without the server storing one.
 */
const props = withDefaults(
  defineProps<{
    initials: string
    seed: string
    category?: ContactCategory
    size?: 'sm' | 'md' | 'lg'
  }>(),
  { size: 'md', category: undefined },
)

const hue = computed(() => {
  let hash = 0
  for (const char of props.seed) {
    hash = (hash * 31 + char.charCodeAt(0)) % 360
  }
  return hash
})
</script>

<template>
  <span
    class="avatar"
    :class="`avatar--${size}`"
    :style="{
      '--avatar-hue': hue,
    }"
    role="img"
    :aria-label="`Avatar for ${initials}`"
  >
    <span class="avatar__text">{{ initials }}</span>
  </span>
</template>

<style scoped>
.avatar {
  position: relative;
  display: grid;
  place-items: center;
  flex: none;
  border-radius: 34%;
  background: linear-gradient(
    140deg,
    hsl(var(--avatar-hue) 78% 62%) 0%,
    hsl(calc(var(--avatar-hue) + 42) 72% 46%) 100%
  );
  color: #0a0d1c;
  font-weight: 750;
  letter-spacing: 0.02em;
  /* Lifted off the card with a matching cast shadow in the brand hue. */
  transform: translateZ(26px);
  box-shadow:
    0 8px 18px hsl(var(--avatar-hue) 70% 30% / 0.55),
    inset 0 1px 0 rgba(255, 255, 255, 0.45);
}

.avatar::after {
  content: '';
  position: absolute;
  inset: 0;
  border-radius: inherit;
  background: linear-gradient(160deg, rgba(255, 255, 255, 0.35), transparent 55%);
  pointer-events: none;
}

.avatar__text {
  position: relative;
}

.avatar--sm {
  width: 2.1rem;
  height: 2.1rem;
  font-size: 0.72rem;
}
.avatar--md {
  width: 3rem;
  height: 3rem;
  font-size: 0.95rem;
}
.avatar--lg {
  width: 4.25rem;
  height: 4.25rem;
  font-size: 1.35rem;
}
</style>
