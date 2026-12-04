<script setup lang="ts">
import { ref, watch } from 'vue'
import Button from 'primevue/button'
import IconField from 'primevue/iconfield'
import InputIcon from 'primevue/inputicon'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import ToggleButton from 'primevue/togglebutton'
import { CONTACT_CATEGORIES } from '@/types/contact'
import type { ContactCategory, ContactSortField } from '@/types/contact'

/**
 * The query bar. It owns no data: every change is emitted and the store decides
 * what to ask the server for. The search box is debounced so typing does not
 * produce one request per keystroke.
 */
const props = defineProps<{
  search: string
  category: ContactCategory | null
  onlyFavorites: boolean
  sortBy: ContactSortField
  descending: boolean
  hasActiveFilters: boolean
  resultCount: number
}>()

const emit = defineEmits<{
  change: [
    patch: {
      search?: string
      category?: ContactCategory | null
      onlyFavorites?: boolean
      sortBy?: ContactSortField
      descending?: boolean
    },
  ]
  reset: []
}>()

const DEBOUNCE_MS = 320

const term = ref(props.search)
let timer: ReturnType<typeof setTimeout> | undefined

watch(
  () => props.search,
  (value) => {
    if (value !== term.value) term.value = value
  },
)

watch(term, (value) => {
  clearTimeout(timer)
  timer = setTimeout(() => emit('change', { search: value }), DEBOUNCE_MS)
})

const categoryOptions = [
  { label: 'All categories', value: null },
  ...CONTACT_CATEGORIES.map((category) => ({ label: category, value: category })),
]

const sortOptions: { label: string; value: ContactSortField }[] = [
  { label: 'Name', value: 'Name' },
  { label: 'E-mail', value: 'Email' },
  { label: 'Date added', value: 'CreatedAt' },
  { label: 'Last change', value: 'UpdatedAt' },
]
</script>

<template>
  <section class="filters glass" aria-label="Filter contacts">
    <IconField class="filters__search">
      <InputIcon class="pi pi-search" />
      <InputText
        v-model="term"
        placeholder="Search by name, e-mail or phone"
        aria-label="Search contacts"
        fluid
      />
    </IconField>

    <Select
      :model-value="category"
      :options="categoryOptions"
      option-label="label"
      option-value="value"
      aria-label="Filter by category"
      class="filters__select"
      @update:model-value="(value) => emit('change', { category: value })"
    />

    <Select
      :model-value="sortBy"
      :options="sortOptions"
      option-label="label"
      option-value="value"
      aria-label="Sort by"
      class="filters__select"
      @update:model-value="(value) => emit('change', { sortBy: value })"
    />

    <Button
      :icon="descending ? 'pi pi-sort-amount-down' : 'pi pi-sort-amount-up'"
      severity="secondary"
      outlined
      :aria-label="descending ? 'Sort ascending' : 'Sort descending'"
      :title="descending ? 'Descending' : 'Ascending'"
      @click="emit('change', { descending: !descending })"
    />

    <ToggleButton
      :model-value="onlyFavorites"
      on-label="Favourites"
      off-label="Favourites"
      on-icon="pi pi-star-fill"
      off-icon="pi pi-star"
      aria-label="Show favourites only"
      @update:model-value="(value) => emit('change', { onlyFavorites: value })"
    />

    <Button
      v-if="hasActiveFilters"
      label="Clear"
      icon="pi pi-filter-slash"
      severity="secondary"
      text
      @click="emit('reset')"
    />

    <p class="filters__count" aria-live="polite">
      {{ resultCount }} {{ resultCount === 1 ? 'contact' : 'contacts' }}
    </p>
  </section>
</template>

<style scoped>
.filters {
  display: flex;
  align-items: center;
  gap: 0.6rem;
  flex-wrap: wrap;
  padding: 0.85rem 1rem;
  border-radius: var(--radius-lg);
}

.filters__search {
  flex: 1 1 16rem;
  min-width: 12rem;
}

.filters__select {
  min-width: 9.5rem;
}

.filters__count {
  margin-left: auto;
  color: var(--text-muted);
  font-size: 0.8rem;
  letter-spacing: 0.04em;
  white-space: nowrap;
}
</style>
