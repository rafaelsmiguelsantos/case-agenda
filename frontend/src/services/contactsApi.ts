import { http } from './httpClient'
import type {
  AgendaStats,
  Contact,
  ContactInput,
  ContactQuery,
  PagedResult,
} from '@/types/contact'

/**
 * One function per API operation. The stores depend on this module, never on
 * axios, which keeps the transport swappable and the tests easy to stub.
 */
export const contactsApi = {
  async search(query: ContactQuery): Promise<PagedResult<Contact>> {
    const { data } = await http.get<PagedResult<Contact>>('/api/contacts', {
      params: toQueryParams(query),
    })
    return data
  },

  async getById(id: string, includeDeleted = false): Promise<Contact> {
    const { data } = await http.get<Contact>(`/api/contacts/${id}`, {
      params: includeDeleted ? { includeDeleted: true } : undefined,
    })
    return data
  },

  async create(input: ContactInput): Promise<Contact> {
    const { data } = await http.post<Contact>('/api/contacts', input)
    return data
  },

  async update(id: string, input: ContactInput): Promise<Contact> {
    const { data } = await http.put<Contact>(`/api/contacts/${id}`, input)
    return data
  },

  async setFavorite(id: string, isFavorite: boolean): Promise<Contact> {
    const { data } = await http.patch<Contact>(`/api/contacts/${id}/favorite`, { isFavorite })
    return data
  },

  async remove(id: string): Promise<void> {
    await http.delete(`/api/contacts/${id}`)
  },

  async restore(id: string): Promise<Contact> {
    const { data } = await http.post<Contact>(`/api/contacts/${id}/restore`)
    return data
  },

  async stats(): Promise<AgendaStats> {
    const { data } = await http.get<AgendaStats>('/api/contacts/stats')
    return data
  },
}

/** Drops empty filters so the request URL shows only what the user actually chose. */
function toQueryParams(query: ContactQuery): Record<string, string | number | boolean> {
  const params: Record<string, string | number | boolean> = {}

  if (query.search?.trim()) params.search = query.search.trim()
  if (query.category) params.category = query.category
  if (query.onlyFavorites) params.onlyFavorites = true
  if (query.deletedOnly) params.deletedOnly = true
  if (query.sortBy) params.sortBy = query.sortBy
  if (query.descending) params.descending = true
  if (query.page) params.page = query.page
  if (query.pageSize) params.pageSize = query.pageSize

  return params
}
