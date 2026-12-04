import { describe, expect, it } from 'vitest'
import { useBusinessRules } from './useBusinessRules'
import type { ApiFailure } from '@/types/problem'

function aFailure(overrides: Partial<ApiFailure> = {}): ApiFailure {
  return { status: 409, code: 'BR-04', message: 'Duplicate.', fieldErrors: {}, ...overrides }
}

describe('useBusinessRules', () => {
  const { hintFor, severityFor, summaryFor, ruleHints } = useBusinessRules()

  it('has a hint for every rule the API can refuse with', () => {
    const expected = [
      'BR-01', 'BR-02', 'BR-03', 'BR-04', 'BR-05', 'BR-06', 'BR-07', 'BR-08',
      'BR-09', 'BR-10', 'BR-11', 'BR-12', 'BR-13', 'BR-14', 'BR-15', 'BR-16', 'BR-17',
    ]

    expect(Object.keys(ruleHints).sort()).toEqual(expected.sort())
  })

  it('returns the hint that matches the code', () => {
    expect(hintFor(aFailure({ code: 'BR-09' }))).toContain('25 favourites')
    expect(hintFor(aFailure({ code: 'BR-12' }))).toContain('1000 contacts')
  })

  it('returns nothing for a failure without a known code', () => {
    expect(hintFor(null)).toBeNull()
    expect(hintFor(aFailure({ code: null }))).toBeNull()
    expect(hintFor(aFailure({ code: 'something.else' }))).toBeNull()
  })

  it('treats server and network problems as errors and rule violations as warnings', () => {
    expect(severityFor(aFailure({ status: 500 }))).toBe('error')
    expect(severityFor(aFailure({ status: 0 }))).toBe('error')
    expect(severityFor(aFailure({ status: 409 }))).toBe('warn')
    expect(severityFor(aFailure({ status: 422 }))).toBe('warn')
  })

  it('summarises a failure by what the user can act on', () => {
    expect(summaryFor(aFailure({ code: 'BR-04' }))).toBe('Business rule BR-04')
    expect(summaryFor(aFailure({ status: 422, code: 'request.invalid' }))).toBe('Check the form')
    expect(summaryFor(aFailure({ status: 500, code: 'server.error' }))).toBe('Request refused')
  })
})
