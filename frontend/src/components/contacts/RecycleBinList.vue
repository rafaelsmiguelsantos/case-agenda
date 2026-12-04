<script setup lang="ts">
import Button from 'primevue/button'
import Column from 'primevue/column'
import DataTable from 'primevue/datatable'
import ContactAvatar from './ContactAvatar.vue'
import CategoryTag from './CategoryTag.vue'
import { useFormatting } from '@/composables/useFormatting'
import { AGENDA_LIMITS } from '@/types/contact'
import type { Contact } from '@/types/contact'

/**
 * The recycle bin is a table, not a card grid: these rows are about a decision
 * (restore or not) rather than about the person, and a table compares them best.
 */
defineProps<{
  contacts: Contact[]
  busy?: boolean
}>()

const emit = defineEmits<{ restore: [contact: Contact] }>()

const { relativeFromNow, formatDateTime } = useFormatting()
</script>

<template>
  <DataTable :value="contacts" data-key="id" class="bin-table" striped-rows>
    <Column header="Contact">
      <template #body="{ data }: { data: Contact }">
        <div class="bin-table__identity">
          <ContactAvatar :initials="data.initials" :seed="data.id" size="sm" />
          <div>
            <p class="bin-table__name">{{ data.name }}</p>
            <p class="bin-table__email">{{ data.email }}</p>
          </div>
        </div>
      </template>
    </Column>

    <Column header="Category">
      <template #body="{ data }: { data: Contact }">
        <CategoryTag :category="data.categoryName" />
      </template>
    </Column>

    <Column header="Phone">
      <template #body="{ data }: { data: Contact }">
        <span class="mono">{{ data.phoneFormatted }}</span>
      </template>
    </Column>

    <Column header="Deleted">
      <template #body="{ data }: { data: Contact }">
        <span :title="formatDateTime(data.updatedAtUtc)">
          {{ relativeFromNow(data.updatedAtUtc) }}
        </span>
      </template>
    </Column>

    <Column class="bin-table__actions">
      <template #body="{ data }: { data: Contact }">
        <Button
          label="Restore"
          icon="pi pi-undo"
          size="small"
          severity="secondary"
          outlined
          :disabled="busy"
          @click="emit('restore', data)"
        />
      </template>
    </Column>

    <template #footer>
      <p class="bin-table__footer">
        Deleted contacts can be restored for up to
        {{ AGENDA_LIMITS.restoreWindowDays }} days (BR-10).
      </p>
    </template>
  </DataTable>
</template>

<style scoped>
.bin-table__identity {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.bin-table__name {
  color: var(--text-strong);
  font-weight: 600;
}

.bin-table__email {
  color: var(--text-faint);
  font-size: 0.8rem;
}

.bin-table :deep(.bin-table__actions) {
  text-align: right;
}

.bin-table__footer {
  color: var(--text-faint);
  font-size: 0.8rem;
}
</style>
