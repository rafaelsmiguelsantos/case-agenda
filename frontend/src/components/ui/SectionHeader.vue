<script setup lang="ts">
defineProps<{
  title: string
  subtitle?: string
  eyebrow?: string
}>()
</script>

<template>
  <header class="section-header">
    <div class="section-header__text">
      <p v-if="eyebrow" class="section-header__eyebrow">{{ eyebrow }}</p>
      <h2>{{ title }}</h2>
      <p v-if="subtitle" class="section-header__subtitle">{{ subtitle }}</p>
    </div>
    <div class="section-header__actions">
      <slot name="actions" />
    </div>
  </header>
</template>

<style scoped>
.section-header {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 1.25rem;
  flex-wrap: wrap;
  margin-bottom: 1.1rem;
}

.section-header__eyebrow {
  color: var(--brand-300);
  font-size: 0.72rem;
  font-weight: 700;
  letter-spacing: 0.16em;
  text-transform: uppercase;
  margin-bottom: 0.35rem;
}

.section-header__subtitle {
  margin-top: 0.3rem;
  color: var(--text-muted);
  font-size: 0.9rem;
  max-width: 60ch;
}

.section-header__actions {
  display: flex;
  align-items: center;
  gap: 0.6rem;
}
</style>
