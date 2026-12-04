import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import StatTile from './StatTile.vue'

describe('StatTile', () => {
  it('renders the label, the value and the hint', () => {
    const wrapper = mount(StatTile, {
      props: { label: 'Contacts', value: 42, icon: 'pi pi-users', hint: '958 slots free' },
    })

    expect(wrapper.text()).toContain('Contacts')
    expect(wrapper.text()).toContain('42')
    expect(wrapper.text()).toContain('958 slots free')
  })

  it('applies the tone as a class so a row of tiles reads as a set', () => {
    const wrapper = mount(StatTile, {
      props: { label: 'Favourites', value: 3, icon: 'pi pi-star', tone: 'amber' },
    })

    expect(wrapper.classes()).toContain('tone-amber')
  })

  it('hides the meter when no progress is given', () => {
    const wrapper = mount(StatTile, {
      props: { label: 'Mobiles', value: 9, icon: 'pi pi-mobile' },
    })

    expect(wrapper.find('.stat-tile__meter').exists()).toBe(false)
  })

  it('clamps the meter to the 0-100% range', () => {
    const over = mount(StatTile, {
      props: { label: 'Quota', value: 1, icon: 'pi pi-users', progress: 1.8 },
    })
    const under = mount(StatTile, {
      props: { label: 'Quota', value: 1, icon: 'pi pi-users', progress: -0.4 },
    })

    expect(over.find('.stat-tile__meter > span').attributes('style')).toContain('width: 100%')
    expect(under.find('.stat-tile__meter > span').attributes('style')).toContain('width: 0%')
  })
})
