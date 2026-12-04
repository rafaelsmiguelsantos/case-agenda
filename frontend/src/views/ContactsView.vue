<script setup lang="ts">
import { onMounted, ref } from 'vue'
import Button from 'primevue/button'
import ConfirmDialog from 'primevue/confirmdialog'
import Paginator from 'primevue/paginator'
import { useConfirm } from 'primevue/useconfirm'
import { useToast } from 'primevue/usetoast'
import AppShell from '@/components/layout/AppShell.vue'
import SectionHeader from '@/components/ui/SectionHeader.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import LoadingGrid from '@/components/ui/LoadingGrid.vue'
import ContactFilters from '@/components/contacts/ContactFilters.vue'
import ContactGrid from '@/components/contacts/ContactGrid.vue'
import ContactFormDialog from '@/components/contacts/ContactFormDialog.vue'
import { useContactsStore } from '@/stores/contacts'
import { useBusinessRules } from '@/composables/useBusinessRules'
import type { Contact, ContactInput } from '@/types/contact'

const contacts = useContactsStore()
const confirm = useConfirm()
const toast = useToast()
const { severityFor, summaryFor, hintFor } = useBusinessRules()

const dialogOpen = ref(false)
const editing = ref<Contact | null>(null)

onMounted(async () => {
  await contacts.applyFilters({ deletedOnly: false, onlyFavorites: false, pageSize: 12 })
  await contacts.loadStats()
})

function openCreate(): void {
  contacts.clearFailure()
  editing.value = null
  dialogOpen.value = true
}

function openEdit(contact: Contact): void {
  contacts.clearFailure()
  editing.value = contact
  dialogOpen.value = true
}

/** Reports whatever the store last recorded, rule code included. */
function reportFailure(): void {
  const failure = contacts.failure
  if (!failure) return

  toast.add({
    severity: severityFor(failure),
    summary: summaryFor(failure),
    detail: [failure.message, hintFor(failure)].filter(Boolean).join(' '),
    life: 6000,
  })
}

async function save(input: ContactInput): Promise<void> {
  const saved = editing.value
    ? await contacts.update(editing.value.id, input)
    : await contacts.create(input)

  if (!saved) {
    // 422 is rendered inside the form; anything else deserves a toast.
    if (contacts.failure?.status !== 422) reportFailure()
    return
  }

  dialogOpen.value = false
  toast.add({
    severity: 'success',
    summary: editing.value ? 'Contact updated' : 'Contact added',
    detail: input.name,
    life: 3500,
  })
  editing.value = null
}

function confirmRemove(contact: Contact): void {
  confirm.require({
    header: 'Delete this contact?',
    message:
      `${contact.name} moves to the recycle bin and can be restored for 30 days (BR-10).`,
    icon: 'pi pi-trash',
    acceptLabel: 'Delete',
    rejectLabel: 'Keep',
    acceptProps: { severity: 'danger' },
    rejectProps: { severity: 'secondary', text: true },
    accept: async () => {
      const done = await contacts.remove(contact.id)

      if (done === null) {
        reportFailure()
        return
      }

      toast.add({
        severity: 'info',
        summary: 'Moved to the bin',
        detail: `${contact.name} can be restored from the recycle bin.`,
        life: 4000,
      })
    },
  })
}

async function toggleFavorite(contact: Contact, isFavorite: boolean): Promise<void> {
  const result = await contacts.setFavorite(contact.id, isFavorite)
  if (result === null) reportFailure()
}
</script>

<template>
  <AppShell>
    <ConfirmDialog />

    <SectionHeader
      eyebrow="Agenda"
      title="Contacts"
      subtitle="Search, filtering, sorting and paging all run on the server."
    >
      <template #actions>
        <Button
          label="New contact"
          icon="pi pi-plus"
          :disabled="contacts.contactQuotaReached"
          :title="contacts.contactQuotaReached ? 'Contact limit reached (BR-12)' : undefined"
          @click="openCreate"
        />
      </template>
    </SectionHeader>

    <ContactFilters
      :search="contacts.query.search"
      :category="contacts.query.category ?? null"
      :only-favorites="contacts.query.onlyFavorites"
      :sort-by="contacts.query.sortBy"
      :descending="contacts.query.descending"
      :has-active-filters="contacts.hasActiveFilters"
      :result-count="contacts.totalItems"
      class="contacts__filters"
      @change="(patch) => contacts.applyFilters(patch)"
      @reset="contacts.resetFilters()"
    />

    <LoadingGrid v-if="contacts.loading && contacts.items.length === 0" :count="6" />

    <ContactGrid
      v-else-if="contacts.items.length > 0"
      :contacts="contacts.items"
      :favorite-quota-reached="contacts.favoriteQuotaReached"
      :busy="contacts.saving"
      @edit="openEdit"
      @remove="confirmRemove"
      @favorite="toggleFavorite"
    />

    <div v-else class="glass">
      <EmptyState
        v-if="contacts.hasActiveFilters"
        icon="pi pi-filter-slash"
        title="Nothing matches those filters"
        message="Widen the search or clear the filters to see the whole agenda again."
      >
        <Button
          label="Clear filters"
          icon="pi pi-filter-slash"
          severity="secondary"
          outlined
          @click="contacts.resetFilters()"
        />
      </EmptyState>

      <EmptyState
        v-else
        icon="pi pi-user-plus"
        title="Your agenda is empty"
        message="Add the first contact and it will land right here."
      >
        <Button label="Add a contact" icon="pi pi-plus" @click="openCreate" />
      </EmptyState>
    </div>

    <Paginator
      v-if="contacts.totalItems > contacts.query.pageSize"
      class="contacts__paginator"
      :rows="contacts.query.pageSize"
      :total-records="contacts.totalItems"
      :first="(contacts.query.page - 1) * contacts.query.pageSize"
      :rows-per-page-options="[6, 12, 24, 48]"
      @page="
        (event) =>
          contacts.applyFilters({ page: event.page + 1, pageSize: event.rows })
      "
    />

    <ContactFormDialog
      v-model:visible="dialogOpen"
      :contact="editing"
      :saving="contacts.saving"
      :failure="contacts.failure"
      @submit="save"
    />
  </AppShell>
</template>

<style scoped>
.contacts__filters {
  margin-bottom: 1.5rem;
}

.contacts__paginator {
  margin-top: 1.75rem;
  background: transparent;
}
</style>
