<script setup lang="ts">
import TiltCard from './TiltCard.vue'

/** One dashboard figure. The tone picks the accent so a row of tiles reads as a set. */
withDefaults(
  defineProps<{
    label: string
    value: number | string
    icon: string
    tone?: 'brand' | 'accent' | 'magenta' | 'lime' | 'amber'
    hint?: string
    /** Optional 0..1 fill, used to show how much of a quota is spent. */
    progress?: number | null
  }>(),
  { tone: 'brand', hint: undefined, progress: null },
)
</script>

<template>
  <TiltCard class="stat-tile" :class="`tone-${tone}`" :max-angle="8" :lift="10" padding="md">
    <div class="stat-tile__head">
      <span class="stat-tile__icon" aria-hidden="true">
        <i :class="icon" />
      </span>
      <span class="stat-tile__label">{{ label }}</span>
    </div>

    <p class="stat-tile__value mono">{{ value }}</p>

    <div v-if="progress !== null" class="stat-tile__meter" role="presentation">
      <span :style="{ width: `${Math.min(Math.max(progress * 100, 0), 100)}%` }" />
    </div>

    <p v-if="hint" class="stat-tile__hint">{{ hint }}</p>
  </TiltCard>
</template>

<style scoped>
.stat-tile {
  --tone: var(--brand-400);
  min-width: 0;
}

.tone-brand {
  --tone: var(--brand-400);
}
.tone-accent {
  --tone: var(--accent-400);
}
.tone-magenta {
  --tone: var(--magenta-400);
}
.tone-lime {
  --tone: var(--lime-400);
}
.tone-amber {
  --tone: var(--amber-400);
}

.stat-tile__head {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}

.stat-tile__icon {
  display: grid;
  place-items: center;
  width: 2.1rem;
  height: 2.1rem;
  border-radius: var(--radius-sm);
  background: color-mix(in srgb, var(--tone) 18%, transparent);
  border: 1px solid color-mix(in srgb, var(--tone) 38%, transparent);
  color: var(--tone);
  font-size: 0.95rem;
  transform: translateZ(14px);
  box-shadow: 0 6px 18px color-mix(in srgb, var(--tone) 22%, transparent);
}

.stat-tile__label {
  color: var(--text-muted);
  font-size: 0.74rem;
  font-weight: 600;
  letter-spacing: 0.1em;
  text-transform: uppercase;
}

.stat-tile__value {
  margin-top: 0.7rem;
  color: var(--text-strong);
  font-size: 2rem;
  font-weight: 700;
  line-height: 1;
  letter-spacing: -0.03em;
}

.stat-tile__meter {
  margin-top: 0.8rem;
  height: 5px;
  border-radius: var(--radius-pill);
  background: rgba(129, 140, 248, 0.14);
  overflow: hidden;
}

.stat-tile__meter > span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: linear-gradient(90deg, var(--tone), color-mix(in srgb, var(--tone) 40%, #fff));
  transition: width var(--t-slow) var(--ease-out-soft);
}

.stat-tile__hint {
  margin-top: 0.55rem;
  color: var(--text-faint);
  font-size: 0.78rem;
}
</style>
