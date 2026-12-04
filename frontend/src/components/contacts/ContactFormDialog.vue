<script setup lang="ts">
import Dialog from 'primevue/dialog'
import ContactForm from './ContactForm.vue'
import type { Contact, ContactInput } from '@/types/contact'
import type { ApiFailure } from '@/types/problem'

/** Thin shell around ContactForm so the form itself never knows about dialogs. */
const props = defineProps<{
  visible: boolean
  contact: Contact | null
  saving: boolean
  failure: ApiFailure | null
}>()

const emit = defineEmits<{
  'update:visible': [value: boolean]
  submit: [input: ContactInput]
}>()

function close(): void {
  if (props.saving) return
  emit('update:visible', false)
}
</script>

<template>
  <Dialog
    :visible="visible"
    modal
    :draggable="false"
    :closable="!saving"
    :header="contact ? 'Edit contact' : 'New contact'"
    :style="{ width: 'min(42rem, 94vw)' }"
    @update:visible="(value) => emit('update:visible', value)"
  >
    <p class="dialog__lead">
      {{
        contact
          ? 'Changes are validated against the same rules the API enforces.'
          : 'E-mail and phone must be unique inside your agenda.'
      }}
    </p>

    <ContactForm
      :contact="contact"
      :saving="saving"
      :failure="failure"
      @submit="(input) => emit('submit', input)"
      @cancel="close"
    />
  </Dialog>
</template>

<style scoped>
.dialog__lead {
  margin-bottom: 1.25rem;
  color: var(--text-muted);
  font-size: 0.88rem;
}
</style>
