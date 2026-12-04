import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import PrimeVue from 'primevue/config'
import ContactForm from './ContactForm.vue'
import { aContact } from '@/tests/factories'
import type { ApiFailure } from '@/types/problem'

function mountForm(props: Partial<InstanceType<typeof ContactForm>['$props']> = {}) {
  return mount(ContactForm, {
    props: { contact: null, saving: false, failure: null, ...props },
    global: { plugins: [PrimeVue] },
  })
}

async function fill(
  wrapper: ReturnType<typeof mountForm>,
  values: { name?: string; email?: string; phone?: string },
) {
  if (values.name !== undefined) await wrapper.find('#contact-name').setValue(values.name)
  if (values.email !== undefined) await wrapper.find('#contact-email').setValue(values.email)
  if (values.phone !== undefined) await wrapper.find('#contact-phone').setValue(values.phone)
}

describe('ContactForm', () => {
  it('starts empty for a new contact', () => {
    const wrapper = mountForm()

    expect((wrapper.find('#contact-name').element as HTMLInputElement).value).toBe('')
    expect(wrapper.text()).toContain('Add contact')
  })

  it('pre-fills every field when editing', () => {
    const contact = aContact({
      name: 'Diego Fonseca',
      email: 'diego@example.com',
      phoneFormatted: '(31) 99112-2334',
      notes: 'Cousin.',
    })

    const wrapper = mountForm({ contact })

    expect((wrapper.find('#contact-name').element as HTMLInputElement).value).toBe('Diego Fonseca')
    expect((wrapper.find('#contact-email').element as HTMLInputElement).value).toBe(
      'diego@example.com',
    )
    expect((wrapper.find('#contact-phone').element as HTMLInputElement).value).toBe(
      '(31) 99112-2334',
    )
    expect(wrapper.text()).toContain('Save changes')
  })

  it('refuses to submit and reports every invalid field (BR-01 to BR-03)', async () => {
    const wrapper = mountForm()

    await fill(wrapper, { name: 'A', email: 'nope', phone: '123' })
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')).toBeUndefined()

    const text = wrapper.text()
    expect(text).toContain('At least 3 characters.')
    expect(text).toContain('That does not look like an e-mail address.')
    expect(text).toContain('10 digits for a landline, 11 for a mobile.')
  })

  it('rejects a mobile number that does not start with 9 (BR-03)', async () => {
    const wrapper = mountForm()

    await fill(wrapper, { name: 'Ana Moraes', email: 'ana@example.com', phone: '11887654321' })
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')).toBeUndefined()
    expect(wrapper.text()).toContain('must start with 9 after the area code')
  })

  it('rejects a landline that does not start with 2 to 5 (BR-03)', async () => {
    const wrapper = mountForm()

    await fill(wrapper, { name: 'Ana Moraes', email: 'ana@example.com', phone: '1160304040' })
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')).toBeUndefined()
    expect(wrapper.text()).toContain('must start with 2 to 5 after the area code')
  })

  it('rejects digits inside a name (BR-01)', async () => {
    const wrapper = mountForm()

    await fill(wrapper, { name: 'Ana 123', email: 'ana@example.com', phone: '11987654321' })
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')).toBeUndefined()
    expect(wrapper.text()).toContain('Letters, spaces, apostrophes, hyphens and dots only.')
  })

  it('previews the normalised phone while typing', async () => {
    const wrapper = mountForm()

    await fill(wrapper, { phone: '+55 11 98765 4321' })

    expect(wrapper.text()).toContain('Stored as (11) 98765-4321')
  })

  it('normalises the payload the same way the backend does', async () => {
    const wrapper = mountForm()

    await fill(wrapper, {
      name: '  ana   beatriz  moraes  ',
      email: '  ANA@Example.com  ',
      phone: '+55 (11) 3030-4040',
    })
    await wrapper.find('form').trigger('submit')

    const payload = wrapper.emitted('submit')?.[0]?.[0]

    expect(payload).toMatchObject({
      name: 'ana beatriz moraes',
      email: 'ANA@Example.com'.trim(),
      phone: '1130304040',
      category: 'Personal',
      notes: null,
    })
  })

  it('counts the characters left in the notes field (BR-08)', async () => {
    const wrapper = mountForm()

    await wrapper.find('#contact-notes').setValue('hello')

    expect(wrapper.text()).toContain('495 characters left')
  })

  it('renders the field errors the server returned', () => {
    const failure: ApiFailure = {
      status: 422,
      code: 'request.invalid',
      message: 'One or more validation errors occurred.',
      fieldErrors: { Email: ['A valid e-mail address is required.'] },
    }

    const wrapper = mountForm({ failure })

    expect(wrapper.text()).toContain('A valid e-mail address is required.')
  })

  it('shows the rule code and a hint for a conflict (BR-04)', () => {
    const failure: ApiFailure = {
      status: 409,
      code: 'BR-04',
      message: "You already have a contact using the e-mail 'ana@example.com'.",
      fieldErrors: {},
    }

    const wrapper = mountForm({ failure })
    const text = wrapper.text()

    expect(text).toContain('BR-04')
    expect(text).toContain('ana@example.com')
    expect(text).toContain('Open the existing contact instead')
  })

  it('emits cancel without validating', async () => {
    const wrapper = mountForm()

    const cancel = wrapper.findAll('button').find((button) => button.text().includes('Cancel'))
    await cancel!.trigger('click')

    expect(wrapper.emitted('cancel')).toHaveLength(1)
  })
})
