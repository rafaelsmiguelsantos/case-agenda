<script setup lang="ts">
import { onMounted } from 'vue'
import Button from 'primevue/button'
import { useToast } from 'primevue/usetoast'
import AppShell from '@/components/layout/AppShell.vue'
import SectionHeader from '@/components/ui/SectionHeader.vue'
import EmptyState from '@/components/ui/EmptyState.vue'
import RecycleBinList from '@/components/contacts/RecycleBinList.vue'
import { useContactsStore } from '@/stores/contacts'
import { useBusinessRules } from '@/composables/useBusinessRules'
import type { Contact } from '@/types/contact'

const contacts = useContactsStore()
const toast = useToast()
const { severityFor, summaryFor, hintFor } = useBusinessRules()

onMounted(async () => {
  await contacts.applyFilters({
    deletedOnly: true,
    onlyFavorites: false,
    category: null,
    search: '',
    sortBy: 'UpdatedAt',
    descending: true,
    pageSize: 25,
  })
})

async function restore(contact: Contact): Promise<void> {
  const restored = await contacts.restore(contact.id)

  if (!restored) {
    const failure = contacts.failure
    if (failure) {
      toast.add({
        severity: severityFor(failure),
        summary: summaryFor(failure),
        detail: [failure.message, hintFor(failure)].filter(Boolean).join(' '),
        life: 6000,
      })
    }
    return
  }

  toast.add({
    severity: 'success',
    summary: 'Contact restored',
    detail: `${contact.name} is back in your agenda.`,
    life: 3500,
  })
}
</script>

<template>
  <AppShell>
    <SectionHeader
      eyebrow="BR-10"
      title="Recycle bin"
      subtitle="Deletion is logical: nothing leaves the database, so a mistake costs one click."
    >
      <template #actions>
        <Button
          label="Back to contacts"
          icon="pi pi-arrow-left"
          severity="secondary"
          outlined
          as="router-link"
          to="/contacts"
        />
      </template>
    </SectionHeader>

    <div class="glass bin">
      <RecycleBinList
        v-if="contacts.items.length > 0"
        :contacts="contacts.items"
        :busy="contacts.saving"
        @restore="restore"
      />

      <EmptyState
        v-else-if="!contacts.loading"
        icon="pi pi-check-circle"
        title="The bin is empty"
        message="Nothing was deleted recently. Everything you have is in the agenda."
      />
    </div>
  </AppShell>
</template>

<style scoped>
.bin {
  padding: 0.5rem 0.75rem;
  overflow: hidden;
}
</style>
