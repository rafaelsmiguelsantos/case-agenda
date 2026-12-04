/** Presentation helpers shared by the contact components. */

const DATE_FORMAT = new Intl.DateTimeFormat('en-GB', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
})

const DATE_TIME_FORMAT = new Intl.DateTimeFormat('en-GB', {
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
})

export function useFormatting() {
  function formatDate(value: string | null | undefined): string {
    if (!value) return '—'

    // A plain "yyyy-MM-dd" is a calendar date, not an instant: parsing it as
    // local midnight keeps a birthday on its own day in every time zone.
    const parsed = new Date(value.length === 10 ? `${value}T00:00:00` : value)
    return Number.isNaN(parsed.getTime()) ? '—' : DATE_FORMAT.format(parsed)
  }

  function formatDateTime(value: string | null | undefined): string {
    if (!value) return '—'

    const parsed = new Date(value)
    return Number.isNaN(parsed.getTime()) ? '—' : DATE_TIME_FORMAT.format(parsed)
  }

  /** "3 days ago", used on the recycle bin so the 30 day window is obvious. */
  function relativeFromNow(value: string | null | undefined): string {
    if (!value) return '—'

    const parsed = new Date(value).getTime()
    if (Number.isNaN(parsed)) return '—'

    const days = Math.floor((Date.now() - parsed) / 86_400_000)

    if (days <= 0) return 'today'
    if (days === 1) return 'yesterday'
    return `${days} days ago`
  }

  return { formatDate, formatDateTime, relativeFromNow }
}
