<script setup lang="ts">
/**
 * The animated room the interface sits in: a perspective grid floor plus a few
 * blurred orbs drifting on separate z-planes. Purely decorative, hidden from
 * assistive technology, and frozen when the reader prefers reduced motion.
 */
</script>

<template>
  <div class="scene" aria-hidden="true">
    <div class="scene__gradient" />
    <div class="scene__grid" />
    <span class="orb orb--brand" />
    <span class="orb orb--accent" />
    <span class="orb orb--magenta" />
    <div class="scene__vignette" />
  </div>
</template>

<style scoped>
.scene {
  position: fixed;
  inset: 0;
  z-index: 0;
  overflow: hidden;
  pointer-events: none;
}

.scene__gradient {
  position: absolute;
  inset: 0;
  background:
    radial-gradient(1200px 700px at 12% -10%, rgba(99, 102, 241, 0.3), transparent 62%),
    radial-gradient(900px 600px at 88% 8%, rgba(6, 182, 212, 0.2), transparent 60%),
    radial-gradient(1000px 800px at 50% 110%, rgba(232, 121, 249, 0.14), transparent 62%),
    linear-gradient(180deg, var(--scene-bg) 0%, var(--scene-bg-soft) 55%, var(--scene-bg) 100%);
}

/* A floor plane laid out in perspective: the strongest depth cue on the page. */
.scene__grid {
  position: absolute;
  inset: -20% -40% -10%;
  background-image:
    linear-gradient(to right, var(--scene-grid) 1px, transparent 1px),
    linear-gradient(to bottom, var(--scene-grid) 1px, transparent 1px);
  background-size: 68px 68px;
  transform: perspective(620px) rotateX(68deg) translateZ(-120px);
  transform-origin: 50% 100%;
  mask-image: linear-gradient(to top, rgba(0, 0, 0, 0.85) 0%, transparent 72%);
  animation: grid-drift 26s linear infinite;
}

.orb {
  position: absolute;
  border-radius: 50%;
  filter: blur(70px);
  opacity: 0.5;
}

.orb--brand {
  width: 34rem;
  height: 34rem;
  top: -10rem;
  left: -8rem;
  background: radial-gradient(circle, rgba(99, 102, 241, 0.75), transparent 70%);
  animation: float-a 22s var(--ease-out-soft) infinite;
}

.orb--accent {
  width: 26rem;
  height: 26rem;
  top: 18%;
  right: -6rem;
  background: radial-gradient(circle, rgba(34, 211, 238, 0.6), transparent 70%);
  animation: float-b 27s var(--ease-out-soft) infinite;
}

.orb--magenta {
  width: 30rem;
  height: 30rem;
  bottom: -12rem;
  left: 28%;
  background: radial-gradient(circle, rgba(232, 121, 249, 0.45), transparent 70%);
  animation: float-c 32s var(--ease-out-soft) infinite;
}

.scene__vignette {
  position: absolute;
  inset: 0;
  background: radial-gradient(130% 90% at 50% 10%, transparent 40%, rgba(4, 6, 18, 0.75) 100%);
}

@keyframes grid-drift {
  from {
    background-position: 0 0;
  }
  to {
    background-position: 0 68px;
  }
}

@keyframes float-a {
  0%,
  100% {
    transform: translate3d(0, 0, 0) scale(1);
  }
  50% {
    transform: translate3d(5rem, 3rem, 0) scale(1.1);
  }
}

@keyframes float-b {
  0%,
  100% {
    transform: translate3d(0, 0, 0) scale(1);
  }
  50% {
    transform: translate3d(-4rem, 5rem, 0) scale(0.92);
  }
}

@keyframes float-c {
  0%,
  100% {
    transform: translate3d(0, 0, 0) scale(1);
  }
  50% {
    transform: translate3d(3rem, -4rem, 0) scale(1.08);
  }
}

@media (prefers-reduced-motion: reduce) {
  .scene__grid,
  .orb {
    animation: none;
  }
}
</style>
