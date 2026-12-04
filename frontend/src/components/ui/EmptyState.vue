<script setup lang="ts">
defineProps<{
  icon: string
  title: string
  message: string
}>()
</script>

<template>
  <div class="empty-state">
    <span class="empty-state__icon" aria-hidden="true">
      <i :class="icon" />
    </span>
    <h3>{{ title }}</h3>
    <p>{{ message }}</p>
    <div class="empty-state__actions">
      <slot />
    </div>
  </div>
</template>

<style scoped>
.empty-state {
  display: grid;
  place-items: center;
  gap: 0.5rem;
  padding: 3.5rem 1.5rem;
  text-align: center;
}

.empty-state__icon {
  display: grid;
  place-items: center;
  width: 4.5rem;
  height: 4.5rem;
  margin-bottom: 0.5rem;
  border-radius: var(--radius-lg);
  background: var(--surface-glass-soft);
  border: 1px solid var(--surface-border);
  color: var(--brand-300);
  font-size: 1.6rem;
  /* Sits on its own z-plane so it reads as an object, not an icon on a wall. */
  transform: perspective(600px) rotateX(16deg) translateZ(20px);
  box-shadow: var(--depth-2);
}

.empty-state p {
  color: var(--text-muted);
  max-width: 44ch;
}

.empty-state__actions {
  margin-top: 1rem;
}
</style>
