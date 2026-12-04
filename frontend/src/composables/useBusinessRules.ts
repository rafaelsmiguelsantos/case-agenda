import { AGENDA_LIMITS } from '@/types/contact'
import type { ApiFailure } from '@/types/problem'

/**
 * Human readable guidance for each business rule the API can refuse a request
 * with. The backend already sends a message; this adds the "what now" that only
 * the UI can know, and keeps the rule catalogue in one place on the client.
 *
 * Rule identifiers and wording follow docs/business-rules.md.
 */
const RULE_HINTS: Record<string, string> = {
  'BR-01': `Use between ${AGENDA_LIMITS.nameMinLength} and ${AGENDA_LIMITS.nameMaxLength} characters, letters only.`,
  'BR-02': 'Check the address: it needs a single @ and a dotted domain.',
  'BR-03': 'Brazilian numbers only: 10 digits for a landline, 11 for a mobile starting with 9.',
  'BR-04': 'Open the existing contact instead, or use a different e-mail address.',
  'BR-05': 'Open the existing contact instead, or use a different phone number.',
  'BR-06': 'Pick one of the listed categories.',
  'BR-07': 'A birth date must be in the past and less than 120 years ago.',
  'BR-08': `Notes are limited to ${AGENDA_LIMITS.maxNotesLength} characters.`,
  'BR-09': `Unstar another contact first: at most ${AGENDA_LIMITS.maxFavorites} favourites are allowed.`,
  'BR-10': `Deleted contacts can only be restored within ${AGENDA_LIMITS.restoreWindowDays} days.`,
  'BR-11': 'That contact belongs to another account.',
  'BR-12': `Delete something first: the agenda holds at most ${AGENDA_LIMITS.maxContacts} contacts.`,
  'BR-13': 'Nothing changed, so nothing was saved.',
  'BR-14': 'Someone changed this contact meanwhile. Reload it and try again.',
  'BR-15': 'Passwords need at least 8 characters, with one letter and one digit.',
  'BR-16': 'That e-mail already has an account. Sign in instead.',
  'BR-17': 'E-mail or password is incorrect.',
}

export function useBusinessRules() {
  function hintFor(failure: ApiFailure | null): string | null {
    if (!failure?.code) return null
    return RULE_HINTS[failure.code] ?? null
  }

  /** Severity used by the toast, derived from the status rather than guessed. */
  function severityFor(failure: ApiFailure): 'error' | 'warn' {
    return failure.status >= 500 || failure.status === 0 ? 'error' : 'warn'
  }

  function summaryFor(failure: ApiFailure): string {
    if (failure.code?.startsWith('BR-')) return `Business rule ${failure.code}`
    if (failure.status === 422) return 'Check the form'
    return 'Request refused'
  }

  return { hintFor, severityFor, summaryFor, ruleHints: RULE_HINTS }
}
