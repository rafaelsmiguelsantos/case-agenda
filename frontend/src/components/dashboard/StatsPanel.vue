<script setup lang="ts">
import { computed } from 'vue'
import StatTile from '@/components/ui/StatTile.vue'
import { AGENDA_LIMITS } from '@/types/contact'
import type { AgendaStats } from '@/types/contact'

/** The dashboard row. Each tile states a figure and, where there is one, its limit. */
const props = defineProps<{ stats: AgendaStats | null }>()

const quotaUsed = computed(() =>
  props.stats ? props.stats.totalContacts / AGENDA_LIMITS.maxContacts : 0,
)

const favoritesUsed = computed(() =>
  props.stats ? props.stats.favorites / AGENDA_LIMITS.maxFavorites : 0,
)
</script>

<template>
  <div v-if="stats" class="stats-panel stage">
    <StatTile
      label="Contacts"
      :value="stats.totalContacts"
      icon="pi pi-users"
      tone="brand"
      :progress="quotaUsed"
      :hint="`${stats.remainingQuota} of ${AGENDA_LIMITS.maxContacts} slots free`"
    />
    <StatTile
      label="Favourites"
      :value="`${stats.favorites} / ${AGENDA_LIMITS.maxFavorites}`"
      icon="pi pi-star-fill"
      tone="amber"
      :progress="favoritesUsed"
      hint="Capped by BR-09"
    />
    <StatTile
      label="Mobile lines"
      :value="stats.mobiles"
      icon="pi pi-mobile"
      tone="accent"
      :hint="`${stats.landlines} landline${stats.landlines === 1 ? '' : 's'}`"
    />
    <StatTile
      label="Birthdays this month"
      :value="stats.birthdaysThisMonth"
      icon="pi pi-calendar"
      tone="magenta"
    />
    <StatTile
      label="In the bin"
      :value="stats.deletedRecoverable"
      icon="pi pi-trash"
      tone="lime"
      :hint="`Recoverable for ${AGENDA_LIMITS.restoreWindowDays} days`"
    />
  </div>
</template>

<style scoped>
.stats-panel {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 12.5rem), 1fr));
  gap: 1rem;
}
</style>
