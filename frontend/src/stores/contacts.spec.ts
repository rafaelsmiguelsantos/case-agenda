import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useContactsStore } from './contacts'
import { contactsApi } from '@/services/contactsApi'
import { aContact, someStats } from '@/tests/factories'
import type { PagedResult } from '@/types/contact'
import type { Contact } from '@/types/contact'

function aPage(items: Contact[], overrides: Partial<PagedResult<Contact>> = {}): PagedResult<Contact> {
  return {
    items,
    page: 1,
    pageSize: 12,
    totalItems: items.length,
    totalPages: 1,
    hasPrevious: false,
    hasNext: false,
    ...overrides,
  }
}

/** Builds the axios-shaped error the HTTP client translates into an ApiFailure. */
function anApiError(status: number, code: string, detail: string, errors?: Record<string, string[]>) {
  return {
    isAxiosError: true,
    response: { status, data: { status, code, detail, errors } },
  }
}

describe('contacts store', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.restoreAllMocks()
  })

  it('loads a page and keeps the totals the server reported', async () => {
    const contacts = [aContact(), aContact()]
    vi.spyOn(contactsApi, 'search').mockResolvedValue(
      aPage(contacts, { totalItems: 30, totalPages: 3 }),
    )

    const store = useContactsStore()
    await store.load()

    expect(store.items).toHaveLength(2)
    expect(store.totalItems).toBe(30)
    expect(store.totalPages).toBe(3)
    expect(store.loading).toBe(false)
    expect(store.failure).toBeNull()
  })

  it('sends the current filters to the API', async () => {
    const search = vi.spyOn(contactsApi, 'search').mockResolvedValue(aPage([]))

    const store = useContactsStore()
    await store.applyFilters({ search: 'ana', category: 'Work', onlyFavorites: true })

    expect(search).toHaveBeenCalledWith(
      expect.objectContaining({ search: 'ana', category: 'Work', onlyFavorites: true, page: 1 }),
    )
  })

  it('resets paging whenever a filter changes', async () => {
    vi.spyOn(contactsApi, 'search').mockResolvedValue(aPage([aContact()]))

    const store = useContactsStore()
    await store.applyFilters({ page: 4 })
    expect(store.query.page).toBe(4)

    await store.applyFilters({ search: 'ana' })
    expect(store.query.page).toBe(1)
  })

  it('steps back a page when a filter leaves the cursor past the end', async () => {
    const search = vi
      .spyOn(contactsApi, 'search')
      .mockResolvedValueOnce(aPage([], { page: 3, totalItems: 12, totalPages: 2 }))
      .mockResolvedValueOnce(aPage([aContact()], { page: 2, totalItems: 12, totalPages: 2 }))

    const store = useContactsStore()
    store.query.page = 3
    await store.load()

    expect(store.query.page).toBe(2)
    expect(store.items).toHaveLength(1)
    expect(search).toHaveBeenCalledTimes(2)
  })

  it('reports a conflict as a failure carrying the rule code', async () => {
    vi.spyOn(contactsApi, 'create').mockRejectedValue(
      anApiError(409, 'BR-04', "You already have a contact using the e-mail 'ana@example.com'."),
    )
    vi.spyOn(contactsApi, 'search').mockResolvedValue(aPage([]))
    vi.spyOn(contactsApi, 'stats').mockResolvedValue(someStats())

    const store = useContactsStore()
    const result = await store.create({
      name: 'Ana Moraes',
      email: 'ana@example.com',
      phone: '11987654321',
      category: 'Work',
      birthDate: null,
      notes: null,
    })

    expect(result).toBeNull()
    expect(store.failure?.status).toBe(409)
    expect(store.failure?.code).toBe('BR-04')
    expect(store.saving).toBe(false)
  })

  it('keeps the field errors of a 422 so the form can place them', async () => {
    vi.spyOn(contactsApi, 'create').mockRejectedValue(
      anApiError(422, 'request.invalid', 'One or more validation errors occurred.', {
        Phone: ['Phone must be a valid Brazilian number.'],
      }),
    )

    const store = useContactsStore()
    await store.create({
      name: 'Ana Moraes',
      email: 'ana@example.com',
      phone: '123',
      category: 'Work',
      birthDate: null,
      notes: null,
    })

    expect(store.failure?.fieldErrors).toEqual({
      Phone: ['Phone must be a valid Brazilian number.'],
    })
  })

  it('refreshes the list and the stats after a successful write', async () => {
    const saved = aContact()
    vi.spyOn(contactsApi, 'update').mockResolvedValue(saved)
    const search = vi.spyOn(contactsApi, 'search').mockResolvedValue(aPage([saved]))
    const stats = vi.spyOn(contactsApi, 'stats').mockResolvedValue(someStats())

    const store = useContactsStore()
    const result = await store.update(saved.id, {
      name: saved.name,
      email: saved.email,
      phone: saved.phone,
      category: 'Work',
      birthDate: null,
      notes: null,
    })

    expect(result).toEqual(saved)
    expect(search).toHaveBeenCalledTimes(1)
    expect(stats).toHaveBeenCalledTimes(1)
  })

  it('knows when the favourite and contact quotas are spent', async () => {
    vi.spyOn(contactsApi, 'stats').mockResolvedValue(
      someStats({ favorites: 25, totalContacts: 1000 }),
    )

    const store = useContactsStore()
    await store.loadStats()

    expect(store.favoriteQuotaReached).toBe(true)
    expect(store.contactQuotaReached).toBe(true)
  })

  it('does not consider the quotas spent before the stats arrive', () => {
    const store = useContactsStore()

    expect(store.favoriteQuotaReached).toBe(false)
    expect(store.contactQuotaReached).toBe(false)
  })

  it('tracks whether any filter is active', async () => {
    vi.spyOn(contactsApi, 'search').mockResolvedValue(aPage([]))

    const store = useContactsStore()
    expect(store.hasActiveFilters).toBe(false)

    await store.applyFilters({ search: '  ' })
    expect(store.hasActiveFilters).toBe(false)

    await store.applyFilters({ search: 'ana' })
    expect(store.hasActiveFilters).toBe(true)

    await store.resetFilters()
    expect(store.hasActiveFilters).toBe(false)
  })

  it('empties the list and records the failure when loading breaks', async () => {
    vi.spyOn(contactsApi, 'search').mockRejectedValue(
      anApiError(500, 'server.error', 'Unexpected error.'),
    )

    const store = useContactsStore()
    store.items = [aContact()]
    await store.load()

    expect(store.items).toEqual([])
    expect(store.totalItems).toBe(0)
    expect(store.failure?.status).toBe(500)
  })
})
