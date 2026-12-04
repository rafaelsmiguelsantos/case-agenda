<script setup lang="ts">
import Skeleton from 'primevue/skeleton'

/** Placeholder laid out exactly like the contact grid, so nothing jumps on load. */
withDefaults(defineProps<{ count?: number }>(), { count: 6 })
</script>

<template>
  <div class="loading-grid" role="status" aria-live="polite">
    <span class="sr-only">Loading contacts</span>
    <div v-for="index in count" :key="index" class="loading-grid__card glass">
      <div class="loading-grid__row">
        <Skeleton shape="circle" size="3rem" />
        <div class="loading-grid__lines">
          <Skeleton width="60%" height="0.9rem" />
          <Skeleton width="85%" height="0.7rem" />
        </div>
      </div>
      <Skeleton width="100%" height="0.7rem" />
      <Skeleton width="45%" height="0.7rem" />
    </div>
  </div>
</template>

<style scoped>
.loading-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(100%, 19rem), 1fr));
  gap: 1.1rem;
}

.loading-grid__card {
  display: grid;
  gap: 0.75rem;
  padding: 1.25rem 1.4rem;
  opacity: 0.6;
}

.loading-grid__row {
  display: flex;
  align-items: center;
  gap: 0.9rem;
}

.loading-grid__lines {
  display: grid;
  gap: 0.45rem;
  flex: 1;
}
</style>
