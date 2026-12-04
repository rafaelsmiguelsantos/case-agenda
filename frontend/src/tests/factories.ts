import type { AgendaStats, Contact } from '@/types/contact'

let sequence = 0

/** Builds a contact shaped exactly like the API's response. */
export function aContact(overrides: Partial<Contact> = {}): Contact {
  sequence += 1

  return {
    id: `00000000-0000-0000-0000-${`${sequence}`.padStart(12, '0')}`,
    name: 'Ana Beatriz Moraes',
    initials: 'AM',
    email: `ana.${sequence}@example.com`,
    phone: '11987654321',
    phoneFormatted: '(11) 98765-4321',
    phoneLineType: 'Mobile',
    category: 2,
    categoryName: 'Work',
    birthDate: '1991-04-12',
    age: 35,
    notes: null,
    isFavorite: false,
    createdAtUtc: '2026-01-10T12:00:00+00:00',
    updatedAtUtc: '2026-01-12T09:30:00+00:00',
    ...overrides,
  }
}

export function someStats(overrides: Partial<AgendaStats> = {}): AgendaStats {
  return {
    totalContacts: 12,
    favorites: 3,
    mobiles: 9,
    landlines: 3,
    birthdaysThisMonth: 1,
    deletedRecoverable: 2,
    byCategory: [
      { category: 2, categoryName: 'Work', count: 7 },
      { category: 1, categoryName: 'Personal', count: 5 },
    ],
    remainingQuota: 988,
    ...overrides,
  }
}
