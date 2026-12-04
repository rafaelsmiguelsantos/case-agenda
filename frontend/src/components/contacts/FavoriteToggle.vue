<script setup lang="ts">
/**
 * The star. It knows about BR-09: once the favourite quota is spent, starring
 * is disabled with an explanation rather than letting the request fail.
 */
const props = withDefaults(
  defineProps<{
    modelValue: boolean
    disabled?: boolean
    quotaReached?: boolean
    busy?: boolean
  }>(),
  { disabled: false, quotaReached: false, busy: false },
)

const emit = defineEmits<{ 'update:modelValue': [value: boolean] }>()

const blocked = () => props.disabled || props.busy || (props.quotaReached && !props.modelValue)

function toggle(): void {
  if (blocked()) return
  emit('update:modelValue', !props.modelValue)
}
</script>

<template>
  <button
    type="button"
    class="favorite"
    :class="{ 'is-on': modelValue }"
    :disabled="blocked()"
    :aria-pressed="modelValue"
    :title="
      quotaReached && !modelValue
        ? 'Favourite limit reached (BR-09)'
        : modelValue
          ? 'Remove from favourites'
          : 'Add to favourites'
    "
    @click.stop="toggle"
  >
    <i :class="modelValue ? 'pi pi-star-fill' : 'pi pi-star'" aria-hidden="true" />
    <span class="sr-only">{{ modelValue ? 'Remove from favourites' : 'Add to favourites' }}</span>
  </button>
</template>

<style scoped>
.favorite {
  display: grid;
  place-items: center;
  width: 2.1rem;
  height: 2.1rem;
  border: 1px solid var(--surface-border);
  border-radius: var(--radius-pill);
  background: var(--surface-glass-soft);
  color: var(--text-muted);
  cursor: pointer;
  /* A control never sits on its own Z plane: see the note in TiltCard.vue. */
  transition:
    transform var(--t-fast) var(--ease-spring),
    color var(--t-fast) var(--ease-out-soft),
    border-color var(--t-fast) var(--ease-out-soft),
    box-shadow var(--t-base) var(--ease-out-soft);
}

.favorite:hover:not(:disabled) {
  color: var(--amber-400);
  border-color: color-mix(in srgb, var(--amber-400) 45%, transparent);
  transform: scale(1.08);
}

.favorite.is-on {
  color: var(--amber-400);
  border-color: color-mix(in srgb, var(--amber-400) 55%, transparent);
  box-shadow: 0 6px 20px color-mix(in srgb, var(--amber-400) 28%, transparent);
}

.favorite:disabled {
  cursor: not-allowed;
  opacity: 0.45;
}
</style>
