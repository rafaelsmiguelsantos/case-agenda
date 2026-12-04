/** Mirror of the API contract. Kept hand written so a server rename breaks the build. */

export const CONTACT_CATEGORIES = ['Personal', 'Work', 'Family', 'Supplier', 'Other'] as const

export type ContactCategory = (typeof CONTACT_CATEGORIES)[number]

export type PhoneLineType = 'Mobile' | 'Landline'

export interface Contact {
  id: string
  name: string
  /** Up to two letters, rendered by the avatar component. */
  initials: string
  email: string
  /** Digits only, as stored by the backend. */
  phone: string
  /** Display mask, e.g. "(11) 98765-4321". */
  phoneFormatted: string
  phoneLineType: PhoneLineType
  category: number
  categoryName: ContactCategory
  birthDate: string | null
  age: number | null
  notes: string | null
  isFavorite: boolean
  createdAtUtc: string
  updatedAtUtc: string
}

/** Payload of both create and update; the backend validates it either way. */
export interface ContactInput {
  name: string
  email: string
  phone: string
  category: ContactCategory
  birthDate: string | null
  notes: string | null
  isFavorite?: boolean
}

export type ContactSortField = 'Name' | 'Email' | 'CreatedAt' | 'UpdatedAt'

export interface ContactQuery {
  search?: string
  category?: ContactCategory | null
  onlyFavorites?: boolean | null
  deletedOnly?: boolean
  sortBy?: ContactSortField
  descending?: boolean
  page?: number
  pageSize?: number
}

export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
  hasPrevious: boolean
  hasNext: boolean
}

export interface CategoryCount {
  category: number
  categoryName: ContactCategory
  count: number
}

export interface AgendaStats {
  totalContacts: number
  favorites: number
  mobiles: number
  landlines: number
  birthdaysThisMonth: number
  deletedRecoverable: number
  byCategory: CategoryCount[]
  remainingQuota: number
}

/** Mirrors the domain limits so the UI can warn before the server refuses. */
export const AGENDA_LIMITS = {
  maxContacts: 1000,
  maxFavorites: 25,
  maxPageSize: 100,
  maxNotesLength: 500,
  nameMinLength: 3,
  nameMaxLength: 120,
  restoreWindowDays: 30,
} as const
