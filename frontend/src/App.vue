<script setup lang="ts">
import Toast from 'primevue/toast'

/**
 * The application root. Routing decides what fills the page; the only thing
 * that lives above the router is the toast surface.
 */
</script>

<template>
  <Toast position="bottom-right" />
  <RouterView v-slot="{ Component }">
    <Transition name="view" mode="out-in">
      <component :is="Component" />
    </Transition>
  </RouterView>
</template>

<style>
/* Screens arrive from the back of the stage, which keeps the depth metaphor
   consistent across navigation. */
.view-enter-active,
.view-leave-active {
  transition:
    opacity var(--t-base) var(--ease-out-soft),
    transform var(--t-base) var(--ease-out-soft);
}

.view-enter-from {
  opacity: 0;
  transform: translate3d(0, 12px, -60px);
}

.view-leave-to {
  opacity: 0;
  transform: translate3d(0, -8px, -40px);
}

@media (prefers-reduced-motion: reduce) {
  .view-enter-active,
  .view-leave-active {
    transition: none;
  }
}
</style>
