import axios, { AxiosError, type AxiosInstance } from 'axios'
import type { ApiFailure, ProblemDetails } from '@/types/problem'

/** Where the session token is read from. Set by the auth store at startup. */
let tokenProvider: () => string | null = () => null

/** Called when the API answers 401, so the app can drop a stale session. */
let onUnauthorized: () => void = () => {}

export function configureHttpClient(options: {
  token: () => string | null
  unauthorized: () => void
}): void {
  tokenProvider = options.token
  onUnauthorized = options.unauthorized
}

export const http: AxiosInstance = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || '',
  headers: { 'Content-Type': 'application/json' },
  timeout: 15_000,
})

http.interceptors.request.use((config) => {
  const token = tokenProvider()

  if (token) {
    config.headers.Authorization = `Bearer ${token}`
  }

  return config
})

http.interceptors.response.use(
  (response) => response,
  (error: AxiosError<ProblemDetails>) => {
    if (error.response?.status === 401) {
      onUnauthorized()
    }

    return Promise.reject(error)
  },
)

/**
 * Turns anything axios can throw into one predictable shape, so no component
 * ever has to know about axios, HTTP status codes or RFC 7807.
 */
export function toApiFailure(error: unknown): ApiFailure {
  if (!axios.isAxiosError(error)) {
    return {
      status: 0,
      code: null,
      message: error instanceof Error ? error.message : 'Something went wrong.',
      fieldErrors: {},
    }
  }

  const axiosError = error as AxiosError<ProblemDetails>
  const problem = axiosError.response?.data

  if (!axiosError.response) {
    return {
      status: 0,
      code: 'network.unreachable',
      message: 'The server could not be reached. Check that the API is running.',
      fieldErrors: {},
    }
  }

  return {
    status: axiosError.response.status,
    code: problem?.code ?? null,
    message: problem?.detail ?? problem?.title ?? defaultMessageFor(axiosError.response.status),
    fieldErrors: problem?.errors ?? {},
  }
}

function defaultMessageFor(status: number): string {
  switch (status) {
    case 400:
      return 'The request was rejected.'
    case 401:
      return 'Your session has expired. Please sign in again.'
    case 403:
      return 'You are not allowed to do that.'
    case 404:
      return 'That item no longer exists.'
    case 409:
      return 'That change conflicts with an existing contact.'
    case 422:
      return 'Please review the highlighted fields.'
    default:
      return 'Unexpected error. Please try again.'
  }
}
