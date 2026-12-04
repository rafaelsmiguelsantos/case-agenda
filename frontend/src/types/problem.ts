/**
 * RFC 7807 problem document as returned by the API. `code` is the project's own
 * extension: it carries the identifier of the business rule that fired, which
 * lets the UI react to a rule instead of matching on prose.
 */
export interface ProblemDetails {
  type?: string
  title?: string
  status: number
  detail?: string
  instance?: string
  code?: string
  errors?: Record<string, string[]>
}

/** A failure already translated into something a component can render. */
export interface ApiFailure {
  status: number
  /** Business rule identifier such as `BR-04`, when the server supplied one. */
  code: string | null
  message: string
  /** Field name to error messages, for form level feedback. */
  fieldErrors: Record<string, string[]>
}
