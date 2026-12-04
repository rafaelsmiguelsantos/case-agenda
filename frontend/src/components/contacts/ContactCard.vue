<script setup lang="ts">
import { computed, ref } from 'vue'
import Button from 'primevue/button'
import ContactAvatar from './ContactAvatar.vue'
import CategoryTag from './CategoryTag.vue'
import FavoriteToggle from './FavoriteToggle.vue'
import { useFormatting } from '@/composables/useFormatting'
import { useTilt } from '@/composables/useTilt'
import type { Contact } from '@/types/contact'

/**
 * A contact as a physical card: it tilts towards the pointer and flips on its
 * vertical axis to show the notes and audit trail on the back. The flip is the
 * reason this component owns its own tilt instead of wrapping TiltCard — the
 * two transforms have to be composed on the same element.
 */
const props = withDefaults(
  defineProps<{
    contact: Contact
    favoriteQuotaReached?: boolean
    busy?: boolean
  }>(),
  { favoriteQuotaReached: false, busy: false },
)

const emit = defineEmits<{
  edit: [contact: Contact]
  remove: [contact: Contact]
  favorite: [contact: Contact, isFavorite: boolean]
}>()

const flipped = ref(false)

const { pointer, isHovered, style, onPointerMove, onPointerDown, onPointerUp, onPointerLeave } =
  useTilt({
    maxAngle: 7,
    lift: 16,
    disabled: () => flipped.value,
  })

const { formatDate, formatDateTime } = useFormatting()

const hasBirthday = computed(() => Boolean(props.contact.birthDate))

const ageLabel = computed(() =>
  props.contact.age == null ? null : `${props.contact.age} years old`,
)

const sheenStyle = computed(() => ({
  opacity: isHovered.value && !flipped.value ? '1' : '0',
  background:
    `radial-gradient(360px circle at ${(pointer.value.x * 100).toFixed(1)}% ` +
    `${(pointer.value.y * 100).toFixed(1)}%, rgba(255,255,255,0.18), transparent 60%)`,
}))

function flip(): void {
  flipped.value = !flipped.value
}
</script>

<template>
  <div
    class="card-slot is-3d"
    :style="style"
    @pointermove="onPointerMove"
    @pointerdown="onPointerDown"
    @pointerup="onPointerUp"
    @pointercancel="onPointerUp"
    @pointerleave="onPointerLeave"
  >
    <div class="card is-3d" :class="{ 'is-flipped': flipped }">
      <!-- Front -->
      <article class="card__face card__face--front glass">
        <span class="card__sheen" :style="sheenStyle" aria-hidden="true" />

        <header class="card__head">
          <ContactAvatar
            :initials="contact.initials"
            :seed="contact.id"
            :category="contact.categoryName"
          />

          <div class="card__identity">
            <h3 :title="contact.name">{{ contact.name }}</h3>
            <CategoryTag :category="contact.categoryName" />
          </div>

          <FavoriteToggle
            :model-value="contact.isFavorite"
            :quota-reached="favoriteQuotaReached"
            :busy="busy"
            @update:model-value="(value) => emit('favorite', contact, value)"
          />
        </header>

        <dl class="card__facts">
          <div class="card__fact">
            <dt><i class="pi pi-envelope" aria-hidden="true" /><span class="sr-only">E-mail</span></dt>
            <dd :title="contact.email">
              <a :href="`mailto:${contact.email}`" @click.stop>{{ contact.email }}</a>
            </dd>
          </div>

          <div class="card__fact">
            <dt><i class="pi pi-phone" aria-hidden="true" /><span class="sr-only">Phone</span></dt>
            <dd class="mono">
              <a :href="`tel:+55${contact.phone}`" @click.stop>{{ contact.phoneFormatted }}</a>
              <span class="card__line-type">{{ contact.phoneLineType }}</span>
            </dd>
          </div>

          <div v-if="hasBirthday" class="card__fact">
            <dt><i class="pi pi-calendar" aria-hidden="true" /><span class="sr-only">Birth date</span></dt>
            <dd>
              {{ formatDate(contact.birthDate) }}
              <span v-if="ageLabel" class="text-faint">· {{ ageLabel }}</span>
            </dd>
          </div>
        </dl>

        <footer class="card__actions">
          <Button
            label="Edit"
            icon="pi pi-pencil"
            size="small"
            severity="secondary"
            text
            @click.stop="emit('edit', contact)"
          />
          <Button
            :label="contact.notes ? 'Notes' : 'Details'"
            icon="pi pi-sync"
            size="small"
            severity="secondary"
            text
            @click.stop="flip"
          />
          <Button
            label="Delete"
            icon="pi pi-trash"
            size="small"
            severity="danger"
            text
            @click.stop="emit('remove', contact)"
          />
        </footer>
      </article>

      <!-- Back -->
      <article class="card__face card__face--back glass">
        <header class="card__back-head">
          <h3>{{ contact.name }}</h3>
          <Button
            icon="pi pi-times"
            size="small"
            severity="secondary"
            text
            rounded
            aria-label="Back to the front of the card"
            @click.stop="flip"
          />
        </header>

        <p v-if="contact.notes" class="card__notes">{{ contact.notes }}</p>
        <p v-else class="card__notes card__notes--empty">No notes on this contact yet.</p>

        <dl class="card__audit">
          <div>
            <dt>Added</dt>
            <dd>{{ formatDateTime(contact.createdAtUtc) }}</dd>
          </div>
          <div>
            <dt>Last change</dt>
            <dd>{{ formatDateTime(contact.updatedAtUtc) }}</dd>
          </div>
        </dl>
      </article>
    </div>
  </div>
</template>

<style scoped>
.card-slot {
  transition: transform var(--t-base) var(--ease-out-soft);
}

/* The flipping element. Both faces live inside it and share its 3D space. */
.card {
  position: relative;
  min-height: 15.5rem;
  transition: transform var(--t-slow) var(--ease-out-soft);
}

.card.is-flipped {
  transform: rotateY(180deg);
}

.card__face {
  position: absolute;
  inset: 0;
  display: flex;
  flex-direction: column;
  padding: 1.15rem 1.3rem;
  backface-visibility: hidden;
  transition: box-shadow var(--t-base) var(--ease-out-soft);
}

/* The front face has to take part in layout so the grid can size the card. */
.card__face--front {
  position: relative;
}

.card__face--back {
  transform: rotateY(180deg);
  background: linear-gradient(140deg, rgba(31, 24, 60, 0.9), rgba(16, 20, 44, 0.86));
}

.card-slot:hover .card__face {
  box-shadow: var(--depth-4);
}

.card__sheen {
  position: absolute;
  inset: 0;
  border-radius: inherit;
  transition: opacity var(--t-base) var(--ease-out-soft);
  mix-blend-mode: soft-light;
  pointer-events: none;
}

.card__head {
  position: relative;
  display: flex;
  align-items: flex-start;
  gap: 0.85rem;
  /* Holds the favourite toggle: see the note in TiltCard.vue. */
}

.card__identity {
  display: grid;
  gap: 0.4rem;
  min-width: 0;
  flex: 1;
}

.card__identity h3 {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.card__identity :deep(.category-tag) {
  justify-self: start;
}

.card__facts {
  position: relative;
  display: grid;
  gap: 0.5rem;
  margin: 1.1rem 0 0;
  /* Holds the e-mail and telephone links: see the note in TiltCard.vue. */
}

.card__fact {
  display: flex;
  align-items: baseline;
  gap: 0.6rem;
  min-width: 0;
  font-size: 0.86rem;
}

.card__fact dt {
  width: 1rem;
  color: var(--text-faint);
  flex: none;
}

.card__fact dd {
  margin: 0;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: var(--text-base);
}

.card__fact a {
  color: inherit;
}

.card__fact a:hover {
  color: var(--brand-300);
}

.card__line-type {
  margin-left: 0.45rem;
  padding: 0.05rem 0.4rem;
  border-radius: var(--radius-pill);
  background: var(--surface-glass-soft);
  color: var(--text-faint);
  font-size: 0.66rem;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

.card__actions {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.25rem;
  margin-top: auto;
  padding-top: 0.9rem;
  border-top: 1px solid var(--surface-border);
  /* Holds the row of actions: see the note in TiltCard.vue. */
}

.card__back-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding-bottom: 0.75rem;
  border-bottom: 1px solid var(--surface-border);
}

.card__notes {
  margin-top: 0.9rem;
  color: var(--text-base);
  font-size: 0.88rem;
  line-height: 1.6;
  overflow-y: auto;
}

.card__notes--empty {
  color: var(--text-faint);
  font-style: italic;
}

.card__audit {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.75rem;
  margin: auto 0 0;
  padding-top: 0.9rem;
  border-top: 1px solid var(--surface-border);
}

.card__audit dt {
  color: var(--text-faint);
  font-size: 0.68rem;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

.card__audit dd {
  margin: 0.2rem 0 0;
  color: var(--text-base);
  font-size: 0.8rem;
}
</style>
