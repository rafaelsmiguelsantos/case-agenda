<script setup lang="ts">
import ContactCard from './ContactCard.vue'
import type { Contact } from '@/types/contact'

/** Lays the cards out on the shared 3D stage and forwards their events upwards. */
defineProps<{
  contacts: Contact[]
  favoriteQuotaReached?: boolean
  busy?: boolean
}>()

const emit = defineEmits<{
  edit: [contact: Contact]
  remove: [contact: Contact]
  favorite: [contact: Contact, isFavorite: boolean]
}>()
</script>

<template>
  <div class="contact-grid stage">
    <ContactCard
      v-for="(contact, index) in contacts"
      :key="contact.id"
      :contact="contact"
      :favorite-quota-reached="favoriteQuotaReached"
      :busy="busy"
      class="contact-grid__item"
      :style="{ animationDelay: `${Math.min(index, 11) * 45}ms` }"
      @edit="emit('edit', $event)"
      @remove="emit('remove', $event)"
      @favorite="(contact, isFavorite) => emit('favorite', contact, isFavorite)"
    />
  </div>
</template>

<style scoped>
.contact-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(100%, 20rem), 1fr));
  gap: 1.15rem;
}

/* Cards arrive from the back of the stage, staggered, so a page of results
   reads as objects landing rather than as a list appearing. */
.contact-grid__item {
  animation: card-land var(--t-slow) var(--ease-out-soft) backwards;
}

@keyframes card-land {
  from {
    opacity: 0;
    transform: translate3d(0, 18px, -180px) rotateX(8deg);
  }
  to {
    opacity: 1;
    transform: translate3d(0, 0, 0) rotateX(0);
  }
}

@media (prefers-reduced-motion: reduce) {
  .contact-grid__item {
    animation: none;
  }
}
</style>
