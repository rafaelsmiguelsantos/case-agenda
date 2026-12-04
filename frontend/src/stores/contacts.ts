import { computed, reactive, ref } from 'vue'
import { defineStore } from 'pinia'
import { contactsApi } from '@/services/contactsApi'
import { toApiFailure } from '@/services/httpClient'
import { AGENDA_LIMITS } from '@/types/contact'
import type {
  AgendaStats,
  Contact,
  ContactInput,
  ContactQuery,
  ContactSortField,
} from '@/types/contact'
import type { ApiFailure } from '@/types/problem'

/** Server driven list state: the server owns filtering, sorting and paging. */
interface ListState {
  search: string
  category: ContactQuery['category']
  onlyFavorites: boolean
  deletedOnly: boolean
  sortBy: ContactSortField
  descending: boolean
  page: number
  pageSize: number
}

const initialList = (): ListState => ({
  search: '',
  category: null,
  onlyFavorites: false,
  deletedOnly: false,
  sortBy: 'Name',
  descending: false,
  page: 1,
  pageSize: 12,
})

export const useContactsStore = defineStore('contacts', () => {
  const items = ref<Contact[]>([])
  const totalItems = ref(0)
  const totalPages = ref(0)
  const stats = ref<AgendaStats | null>(null)

  const loading = ref(false)
  const saving = ref(false)
  const failure = ref<ApiFailure | null>(null)

  const query = reactive<ListState>(initialList())

  const isEmpty = computed(() => !loading.value && items.value.length === 0)

  const hasActiveFilters = computed(
    () => query.search.trim() !== '' || query.category !== null || query.onlyFavorites,
  )

  /** BR-09 surfaced in the UI: the star is disabled once the quota is reached. */
  const favoriteQuotaReached = computed(
    () => (stats.value?.favorites ?? 0) >= AGENDA_LIMITS.maxFavorites,
  )

  /** BR-12 surfaced in the UI: the create button explains itself when full. */
  const contactQuotaReached = computed(
    () => (stats.value?.totalContacts ?? 0) >= AGENDA_LIMITS.maxContacts,
  )

  async function load(): Promise<void> {
    loading.value = true
    failure.value = null

    try {
      const page = await contactsApi.search({ ...query })

      items.value = page.items
      totalItems.value = page.totalItems
      totalPages.value = page.totalPages

      // A filter change can leave the cursor past the last page; step back once
      // rather than showing an empty list the user cannot explain.
      if (page.items.length === 0 && page.totalItems > 0 && query.page > 1) {
        query.page = Math.min(query.page - 1, page.totalPages || 1)
        await load()
      }
    } catch (error) {
      failure.value = toApiFailure(error)
      items.value = []
      totalItems.value = 0
      totalPages.value = 0
    } finally {
      loading.value = false
    }
  }

  async function loadStats(): Promise<void> {
    try {
      stats.value = await contactsApi.stats()
    } catch (error) {
      failure.value = toApiFailure(error)
    }
  }

  async function refresh(): Promise<void> {
    await Promise.all([load(), loadStats()])
  }

  /**
   * Wraps a write so every caller gets the same contract: the saved contact on
   * success, or null plus a populated `failure` the form can render field by field.
   */
  async function write<T>(action: () => Promise<T>): Promise<T | null> {
    saving.value = true
    failure.value = null

    try {
      const result = await action()
      await refresh()
      return result
    } catch (error) {
      failure.value = toApiFailure(error)
      return null
    } finally {
      saving.value = false
    }
  }

  const create = (input: ContactInput) => write(() => contactsApi.create(input))

  const update = (id: string, input: ContactInput) => write(() => contactsApi.update(id, input))

  const remove = (id: string) => write(() => contactsApi.remove(id))

  const restore = (id: string) => write(() => contactsApi.restore(id))

  const setFavorite = (id: string, isFavorite: boolean) =>
    write(() => contactsApi.setFavorite(id, isFavorite))

  function applyFilters(patch: Partial<ListState>): Promise<void> {
    Object.assign(query, patch)

    // Any filter change restarts paging, unless the page itself is what changed.
    if (!('page' in patch)) {
      query.page = 1
    }

    return load()
  }

  function resetFilters(): Promise<void> {
    Object.assign(query, initialList())
    return load()
  }

  function clearFailure(): void {
    failure.value = null
  }

  return {
    items,
    totalItems,
    totalPages,
    stats,
    loading,
    saving,
    failure,
    query,
    isEmpty,
    hasActiveFilters,
    favoriteQuotaReached,
    contactQuotaReached,
    load,
    loadStats,
    refresh,
    create,
    update,
    remove,
    restore,
    setFavorite,
    applyFilters,
    resetFilters,
    clearFailure,
  }
})
