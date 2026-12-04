import { describe, expect, it } from 'vitest'
import { toApiFailure } from './httpClient'

/** The translation layer every component depends on, so it is pinned by tests. */
describe('toApiFailure', () => {
  it('reads the business rule code out of a problem document', () => {
    const failure = toApiFailure({
      isAxiosError: true,
      response: {
        status: 409,
        data: { status: 409, code: 'BR-05', detail: 'Phone already used.' },
      },
    })

    expect(failure).toEqual({
      status: 409,
      code: 'BR-05',
      message: 'Phone already used.',
      fieldErrors: {},
    })
  })

  it('keeps the field errors of a validation problem', () => {
    const failure = toApiFailure({
      isAxiosError: true,
      response: {
        status: 422,
        data: {
          status: 422,
          code: 'request.invalid',
          title: 'Validation failed',
          errors: { Name: ['Name is required.'] },
        },
      },
    })

    expect(failure.status).toBe(422)
    expect(failure.message).toBe('Validation failed')
    expect(failure.fieldErrors.Name).toEqual(['Name is required.'])
  })

  it('explains an unreachable server instead of showing nothing', () => {
    const failure = toApiFailure({ isAxiosError: true, response: undefined, message: 'timeout' })

    expect(failure.status).toBe(0)
    expect(failure.code).toBe('network.unreachable')
    expect(failure.message).toContain('could not be reached')
  })

  it('falls back to a message per status when the body carries none', () => {
    expect(
      toApiFailure({ isAxiosError: true, response: { status: 404, data: undefined } }).message,
    ).toBe('That item no longer exists.')

    expect(
      toApiFailure({ isAxiosError: true, response: { status: 401, data: undefined } }).message,
    ).toContain('session has expired')
  })

  it('handles something that is not an axios error at all', () => {
    const failure = toApiFailure(new Error('boom'))

    expect(failure.status).toBe(0)
    expect(failure.message).toBe('boom')
  })
})
