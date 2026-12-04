import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import PrimeVue from 'primevue/config'
import ContactCard from './ContactCard.vue'
import FavoriteToggle from './FavoriteToggle.vue'
import { aContact } from '@/tests/factories'

function mountCard(props: Partial<InstanceType<typeof ContactCard>['$props']> = {}) {
  return mount(ContactCard, {
    props: { contact: aContact(), ...props },
    global: { plugins: [PrimeVue] },
  })
}

describe('ContactCard', () => {
  it('shows the contact the way the API formatted it', () => {
    const contact = aContact({
      name: 'Camila Nogueira',
      email: 'camila@example.com',
      phoneFormatted: '(41) 3322-4455',
      phoneLineType: 'Landline',
      categoryName: 'Supplier',
      initials: 'CN',
    })

    const wrapper = mountCard({ contact })
    const text = wrapper.text()

    expect(text).toContain('Camila Nogueira')
    expect(text).toContain('camila@example.com')
    expect(text).toContain('(41) 3322-4455')
    expect(text).toContain('Landline')
    expect(text).toContain('Supplier')
    expect(wrapper.text()).toContain('CN')
  })

  it('renders the birth date and age only when there is one', () => {
    expect(mountCard({ contact: aContact({ birthDate: '1991-04-12', age: 35 }) }).text())
      .toContain('35 years old')

    expect(mountCard({ contact: aContact({ birthDate: null, age: null }) }).text())
      .not.toContain('years old')
  })

  it('emits edit and remove with the contact', async () => {
    const contact = aContact()
    const wrapper = mountCard({ contact })

    const buttons = wrapper.findAll('button')
    const edit = buttons.find((button) => button.text().includes('Edit'))
    const remove = buttons.find((button) => button.text().includes('Delete'))

    await edit!.trigger('click')
    await remove!.trigger('click')

    expect(wrapper.emitted('edit')?.[0]).toEqual([contact])
    expect(wrapper.emitted('remove')?.[0]).toEqual([contact])
  })

  it('emits the new favourite value when the star is pressed', async () => {
    const contact = aContact({ isFavorite: false })
    const wrapper = mountCard({ contact })

    await wrapper.findComponent(FavoriteToggle).find('button').trigger('click')

    expect(wrapper.emitted('favorite')?.[0]).toEqual([contact, true])
  })

  it('blocks starring a new favourite once the quota is reached (BR-09)', async () => {
    const wrapper = mountCard({
      contact: aContact({ isFavorite: false }),
      favoriteQuotaReached: true,
    })

    const star = wrapper.findComponent(FavoriteToggle).find('button')

    expect(star.attributes('disabled')).toBeDefined()
    expect(star.attributes('title')).toContain('BR-09')

    await star.trigger('click')
    expect(wrapper.emitted('favorite')).toBeUndefined()
  })

  it('still allows unstarring when the quota is reached', async () => {
    const wrapper = mountCard({
      contact: aContact({ isFavorite: true }),
      favoriteQuotaReached: true,
    })

    await wrapper.findComponent(FavoriteToggle).find('button').trigger('click')

    expect(wrapper.emitted('favorite')?.[0]?.[1]).toBe(false)
  })

  it('flips to the back and shows the notes', async () => {
    const wrapper = mountCard({ contact: aContact({ notes: 'Calls on weekends.' }) })

    expect(wrapper.find('.card').classes()).not.toContain('is-flipped')

    const flip = wrapper.findAll('button').find((button) => button.text().includes('Notes'))
    await flip!.trigger('click')

    expect(wrapper.find('.card').classes()).toContain('is-flipped')
    expect(wrapper.find('.card__face--back').text()).toContain('Calls on weekends.')
  })

  it('says so on the back when there are no notes', async () => {
    const wrapper = mountCard({ contact: aContact({ notes: null }) })

    const flip = wrapper.findAll('button').find((button) => button.text().includes('Details'))
    await flip!.trigger('click')

    expect(wrapper.find('.card__face--back').text()).toContain('No notes on this contact yet.')
  })

  it('tilts towards the pointer and returns flat when it leaves', async () => {
    const wrapper = mountCard()
    const slot = wrapper.find('.card-slot')

    expect(slot.attributes('style')).toContain('rotateX(0deg)')

    await slot.trigger('pointermove', { clientX: 300, clientY: 0 })
    // The transform is written on the next animation frame.
    await new Promise((resolve) => setTimeout(resolve, 50))
    await wrapper.vm.$nextTick()

    const tilted = wrapper.find('.card-slot').attributes('style') ?? ''
    expect(tilted).toMatch(/rotateY\(7\.00deg\)/)
    expect(tilted).toMatch(/rotateX\(7\.00deg\)/)

    await slot.trigger('pointerleave')
    expect(wrapper.find('.card-slot').attributes('style')).toContain('rotateX(0deg)')
  })
})

describe('ContactCard without optional data', () => {
  it('never prints "undefined" when the optional fields are absent', () => {
    const wrapper = mount(ContactCard, {
      props: {
        // A client that drops nulls would hand the card `undefined` here; the
        // card must behave the same way it does for an explicit null.
        contact: { ...aContact(), birthDate: undefined, age: undefined, notes: undefined } as never,
      },
      global: { plugins: [PrimeVue] },
    })

    expect(wrapper.text()).not.toContain('undefined')
    expect(wrapper.find('.card__facts').text()).not.toContain('—')
  })
})
