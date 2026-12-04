import { afterEach, describe, expect, it, vi } from 'vitest'
import { useFormatting } from './useFormatting'

describe('useFormatting', () => {
  const { formatDate, formatDateTime, relativeFromNow } = useFormatting()

  afterEach(() => {
    vi.useRealTimers()
  })

  it('formats a plain date without shifting it across time zones', () => {
    expect(formatDate('1991-04-12')).toBe('12 Apr 1991')
  })

  it('formats a timestamp', () => {
    expect(formatDateTime('2026-01-12T09:30:00Z')).toContain('12 Jan 2026')
  })

  it('shows a dash when there is no value', () => {
    expect(formatDate(null)).toBe('—')
    expect(formatDate(undefined)).toBe('—')
    expect(formatDateTime(null)).toBe('—')
    expect(relativeFromNow(null)).toBe('—')
  })

  it('shows a dash for something that is not a date', () => {
    expect(formatDate('not-a-date')).toBe('—')
    expect(formatDateTime('not-a-date')).toBe('—')
  })

  it('describes how long ago something happened', () => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date('2026-05-10T12:00:00Z'))

    expect(relativeFromNow('2026-05-10T08:00:00Z')).toBe('today')
    expect(relativeFromNow('2026-05-09T08:00:00Z')).toBe('yesterday')
    expect(relativeFromNow('2026-05-01T12:00:00Z')).toBe('9 days ago')
  })
})
