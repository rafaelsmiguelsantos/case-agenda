<script setup lang="ts">
import SceneBackground from '@/components/ui/SceneBackground.vue'
import AppTopBar from './AppTopBar.vue'

/** The frame every authenticated screen sits in. */
</script>

<template>
  <div class="shell">
    <SceneBackground />
    <AppTopBar />
    <main class="shell__main stage">
      <slot />
    </main>
    <footer class="shell__footer">
      <p>
        Agenda — technical case study ·
        <a href="/swagger" target="_blank" rel="noopener">API reference</a>
      </p>
    </footer>
  </div>
</template>

<style scoped>
.shell {
  position: relative;
  z-index: 1;
  display: flex;
  flex-direction: column;
  min-height: 100vh;
}

.shell__main {
  width: 100%;
  max-width: 78rem;
  margin: 0 auto;
  padding: 1.75rem 1.5rem 3rem;
  flex: 1;
}

.shell__footer {
  padding: 1.25rem 1.5rem 2rem;
  color: var(--text-faint);
  font-size: 0.8rem;
  text-align: center;
}

@media (max-width: 40rem) {
  .shell__main {
    padding: 1.25rem 1rem 2.5rem;
  }
}
</style>
