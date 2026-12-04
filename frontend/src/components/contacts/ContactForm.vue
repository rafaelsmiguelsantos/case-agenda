<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue'
import Button from 'primevue/button'
import DatePicker from 'primevue/datepicker'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import Select from 'primevue/select'
import Textarea from 'primevue/textarea'
import { useBusinessRules } from '@/composables/useBusinessRules'
import { AGENDA_LIMITS, CONTACT_CATEGORIES } from '@/types/contact'
import type { Contact, ContactCategory, ContactInput } from '@/types/contact'
import type { ApiFailure } from '@/types/problem'

/**
 * The single form used for both create and edit.
 *
 * Validation is deliberately duplicated here and on the server: this copy is
 * for the user's benefit (instant, field level), the server's copy is the one
 * that decides. The rules are kept in step by sharing the limits in
 * `AGENDA_LIMITS` and by rendering the server's field errors when they arrive.
 */
const props = defineProps<{
  contact: Contact | null
  saving: boolean
  failure: ApiFailure | null
}>()

const emit = defineEmits<{
  submit: [input: ContactInput]
  cancel: []
}>()

const { hintFor } = useBusinessRules()

interface FormState {
  name: string
  email: string
  phone: string
  category: ContactCategory
  birthDate: Date | null
  notes: string
}

const form = reactive<FormState>(emptyForm())
const touched = ref<Record<keyof FormState, boolean>>({
  name: false,
  email: false,
  phone: false,
  category: false,
  birthDate: false,
  notes: false,
})

function emptyForm(): FormState {
  return {
    name: '',
    email: '',
    phone: '',
    category: 'Personal',
    birthDate: null,
    notes: '',
  }
}

watch(
  () => props.contact,
  (contact) => {
    Object.assign(form, contact ? toForm(contact) : emptyForm())
    touched.value = {
      name: false,
      email: false,
      phone: false,
      category: false,
      birthDate: false,
      notes: false,
    }
  },
  { immediate: true },
)

function toForm(contact: Contact): FormState {
  return {
    name: contact.name,
    email: contact.email,
    phone: contact.phoneFormatted,
    category: contact.categoryName,
    birthDate: contact.birthDate ? new Date(`${contact.birthDate}T00:00:00`) : null,
    notes: contact.notes ?? '',
  }
}

/* ---- Client side mirror of BR-01, BR-02, BR-03, BR-07 and BR-08 --------- */

const NAME_PATTERN = /^[\p{L}\p{M}\s'\-.]+$/u
const EMAIL_PATTERN = /^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$/

/** Same normalisation the backend applies, so the preview matches what is stored. */
function digitsOf(value: string): string {
  const digits = value.replace(/\D/g, '')
  return (digits.length === 12 || digits.length === 13) && digits.startsWith('55')
    ? digits.slice(2)
    : digits
}

const errors = computed(() => {
  const found: Partial<Record<keyof FormState, string>> = {}

  const name = form.name.trim().replace(/\s+/g, ' ')
  if (!name) {
    found.name = 'Name is required.'
  } else if (name.length < AGENDA_LIMITS.nameMinLength) {
    found.name = `At least ${AGENDA_LIMITS.nameMinLength} characters.`
  } else if (name.length > AGENDA_LIMITS.nameMaxLength) {
    found.name = `At most ${AGENDA_LIMITS.nameMaxLength} characters.`
  } else if (!NAME_PATTERN.test(name)) {
    found.name = 'Letters, spaces, apostrophes, hyphens and dots only.'
  }

  const email = form.email.trim()
  if (!email) {
    found.email = 'E-mail is required.'
  } else if (!EMAIL_PATTERN.test(email)) {
    found.email = 'That does not look like an e-mail address.'
  }

  const digits = digitsOf(form.phone)
  if (!digits) {
    found.phone = 'Phone is required.'
  } else if (digits.length !== 10 && digits.length !== 11) {
    found.phone = '10 digits for a landline, 11 for a mobile.'
  } else if (Number(digits.slice(0, 2)) < 11) {
    found.phone = 'Area code must be between 11 and 99.'
  } else if (digits.length === 11 && digits[2] !== '9') {
    found.phone = 'An 11 digit number must start with 9 after the area code.'
  } else if (digits.length === 10 && !'2345'.includes(digits[2] ?? '')) {
    found.phone = 'A 10 digit number must start with 2 to 5 after the area code.'
  }

  if (form.birthDate) {
    const today = new Date()
    if (form.birthDate > today) {
      found.birthDate = 'Birth date cannot be in the future.'
    } else if (today.getFullYear() - form.birthDate.getFullYear() > 120) {
      found.birthDate = 'That is more than 120 years ago.'
    }
  }

  if (form.notes.trim().length > AGENDA_LIMITS.maxNotesLength) {
    found.notes = `At most ${AGENDA_LIMITS.maxNotesLength} characters.`
  }

  return found
})

const isValid = computed(() => Object.keys(errors.value).length === 0)

/** Server side field errors, keyed the way the client names its fields. */
const serverErrors = computed<Partial<Record<keyof FormState, string>>>(() => {
  const incoming = props.failure?.fieldErrors ?? {}
  const mapped: Partial<Record<keyof FormState, string>> = {}

  for (const [field, messages] of Object.entries(incoming)) {
    const key = (field.charAt(0).toLowerCase() + field.slice(1)) as keyof FormState
    if (key in form && messages.length > 0) {
      mapped[key] = messages[0]
    }
  }

  return mapped
})

function errorFor(field: keyof FormState): string | undefined {
  if (serverErrors.value[field]) return serverErrors.value[field]
  return touched.value[field] ? errors.value[field] : undefined
}

const ruleHint = computed(() => hintFor(props.failure))

/** Shown live under the phone field, so the normalisation is never a surprise. */
const phonePreview = computed(() => {
  const digits = digitsOf(form.phone)
  if (digits.length === 11) return `(${digits.slice(0, 2)}) ${digits.slice(2, 7)}-${digits.slice(7)}`
  if (digits.length === 10) return `(${digits.slice(0, 2)}) ${digits.slice(2, 6)}-${digits.slice(6)}`
  return null
})

const notesLeft = computed(() => AGENDA_LIMITS.maxNotesLength - form.notes.trim().length)

function markAllTouched(): void {
  touched.value = {
    name: true,
    email: true,
    phone: true,
    category: true,
    birthDate: true,
    notes: true,
  }
}

function submit(): void {
  markAllTouched()

  if (!isValid.value) return

  emit('submit', {
    name: form.name.trim().replace(/\s+/g, ' '),
    email: form.email.trim(),
    phone: digitsOf(form.phone),
    category: form.category,
    birthDate: form.birthDate ? toIsoDate(form.birthDate) : null,
    notes: form.notes.trim() === '' ? null : form.notes.trim(),
  })
}

/** Local calendar date, not UTC: a birthday must not shift by a time zone. */
function toIsoDate(date: Date): string {
  const month = `${date.getMonth() + 1}`.padStart(2, '0')
  const day = `${date.getDate()}`.padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}
</script>

<template>
  <form class="contact-form" novalidate @submit.prevent="submit">
    <Message
      v-if="failure && failure.status !== 422"
      severity="warn"
      :closable="false"
      class="contact-form__banner"
    >
      <strong v-if="failure.code">{{ failure.code }} — </strong>{{ failure.message }}
      <span v-if="ruleHint" class="contact-form__hint">{{ ruleHint }}</span>
    </Message>

    <div class="contact-form__grid">
      <div class="field field--wide">
        <label for="contact-name">Full name</label>
        <InputText
          id="contact-name"
          v-model="form.name"
          :invalid="Boolean(errorFor('name'))"
          autocomplete="name"
          placeholder="Ana Beatriz Moraes"
          fluid
          @blur="touched.name = true"
        />
        <small v-if="errorFor('name')" class="field__error">{{ errorFor('name') }}</small>
      </div>

      <div class="field">
        <label for="contact-email">E-mail</label>
        <InputText
          id="contact-email"
          v-model="form.email"
          type="email"
          :invalid="Boolean(errorFor('email'))"
          autocomplete="email"
          placeholder="ana@example.com"
          fluid
          @blur="touched.email = true"
        />
        <small v-if="errorFor('email')" class="field__error">{{ errorFor('email') }}</small>
      </div>

      <div class="field">
        <label for="contact-phone">Phone</label>
        <InputText
          id="contact-phone"
          v-model="form.phone"
          :invalid="Boolean(errorFor('phone'))"
          autocomplete="tel"
          placeholder="(11) 98765-4321"
          fluid
          @blur="touched.phone = true"
        />
        <small v-if="errorFor('phone')" class="field__error">{{ errorFor('phone') }}</small>
        <small v-else-if="phonePreview" class="field__help mono">
          Stored as {{ phonePreview }}
        </small>
      </div>

      <div class="field">
        <label for="contact-category">Category</label>
        <Select
          id="contact-category"
          v-model="form.category"
          :options="[...CONTACT_CATEGORIES]"
          fluid
        />
      </div>

      <div class="field">
        <label for="contact-birth">Birth date <span class="field__optional">optional</span></label>
        <DatePicker
          id="contact-birth"
          v-model="form.birthDate"
          date-format="dd/mm/yy"
          :max-date="new Date()"
          show-icon
          icon-display="input"
          :invalid="Boolean(errorFor('birthDate'))"
          placeholder="dd/mm/yyyy"
          fluid
          @blur="touched.birthDate = true"
        />
        <small v-if="errorFor('birthDate')" class="field__error">{{ errorFor('birthDate') }}</small>
      </div>

      <div class="field field--wide">
        <label for="contact-notes">Notes <span class="field__optional">optional</span></label>
        <Textarea
          id="contact-notes"
          v-model="form.notes"
          rows="3"
          auto-resize
          :invalid="Boolean(errorFor('notes'))"
          placeholder="Anything worth remembering about this contact."
          fluid
          @blur="touched.notes = true"
        />
        <div class="field__footer">
          <small v-if="errorFor('notes')" class="field__error">{{ errorFor('notes') }}</small>
          <small :class="notesLeft < 0 ? 'field__error' : 'field__help'">
            {{ notesLeft }} characters left
          </small>
        </div>
      </div>
    </div>

    <footer class="contact-form__actions">
      <Button
        label="Cancel"
        severity="secondary"
        text
        type="button"
        :disabled="saving"
        @click="emit('cancel')"
      />
      <Button
        :label="contact ? 'Save changes' : 'Add contact'"
        :icon="contact ? 'pi pi-check' : 'pi pi-plus'"
        type="submit"
        :loading="saving"
      />
    </footer>
  </form>
</template>

<style scoped>
.contact-form__banner {
  margin-bottom: 1rem;
}

.contact-form__hint {
  display: block;
  margin-top: 0.25rem;
  color: var(--text-muted);
  font-size: 0.82rem;
}

.contact-form__grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 1rem 1.1rem;
}

.field {
  display: grid;
  gap: 0.4rem;
  align-content: start;
}

.field--wide {
  grid-column: 1 / -1;
}

.field label {
  color: var(--text-muted);
  font-size: 0.78rem;
  font-weight: 650;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.field__optional {
  margin-left: 0.35rem;
  color: var(--text-faint);
  font-weight: 500;
  letter-spacing: 0.02em;
  text-transform: none;
}

.field__error {
  color: var(--rose-400);
  font-size: 0.78rem;
}

.field__help {
  color: var(--text-faint);
  font-size: 0.78rem;
}

.field__footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
}

.contact-form__actions {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 0.6rem;
  margin-top: 1.5rem;
}

@media (max-width: 36rem) {
  .contact-form__grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
