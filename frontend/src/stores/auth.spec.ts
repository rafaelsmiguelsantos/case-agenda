import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useAuthStore } from './auth'
import { authApi } from '@/services/authApi'
import type { Authentication } from '@/types/auth'

const STORAGE_KEY = 'agenda.session'

function anAuthentication(overrides: Partial<Authentication> = {}): Authentication {
  return {
    userId: '11111111-1111-1111-1111-111111111111',
    displayName: 'Demo User',
    email: 'demo@agenda.dev',
    accessToken: 'a.jwt.token',
    expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
    ...overrides,
  }
}

describe('auth store', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    vi.restoreAllMocks()
  })

  it('starts signed out when nothing is stored', () => {
    const auth = useAuthStore()

    expect(auth.isAuthenticated).toBe(false)
    expect(auth.session).toBeNull()
  })

  it('stores the session after a successful login', async () => {
    vi.spyOn(authApi, 'login').mockResolvedValue(anAuthentication())

    const auth = useAuthStore()
    const ok = await auth.login({ email: 'demo@agenda.dev', password: 'agenda123' })

    expect(ok).toBe(true)
    expect(auth.isAuthenticated).toBe(true)
    expect(auth.displayName).toBe('Demo User')
    expect(JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}').accessToken).toBe('a.jwt.token')
  })

  it('keeps the failure and stays signed out when the credentials are wrong', async () => {
    vi.spyOn(authApi, 'login').mockRejectedValue({
      isAxiosError: true,
      response: {
        status: 401,
        data: {
          status: 401,
          code: 'auth.invalid-credentials',
          detail: 'E-mail or password is incorrect.',
        },
      },
    })

    const auth = useAuthStore()
    const ok = await auth.login({ email: 'demo@agenda.dev', password: 'wrong' })

    expect(ok).toBe(false)
    expect(auth.isAuthenticated).toBe(false)
    expect(auth.failure?.code).toBe('auth.invalid-credentials')
    expect(localStorage.getItem(STORAGE_KEY)).toBeNull()
  })

  it('derives initials from the display name', async () => {
    vi.spyOn(authApi, 'login').mockResolvedValue(
      anAuthentication({ displayName: 'Ana Beatriz Moraes' }),
    )

    const auth = useAuthStore()
    await auth.login({ email: 'ana@agenda.dev', password: 'agenda123' })

    expect(auth.initials).toBe('AB')
  })

  it('drops a stored session whose token has already expired', () => {
    localStorage.setItem(
      STORAGE_KEY,
      JSON.stringify(anAuthentication({ expiresAtUtc: new Date(Date.now() - 1000).toISOString() })),
    )

    const auth = useAuthStore()

    expect(auth.isAuthenticated).toBe(false)
    expect(localStorage.getItem(STORAGE_KEY)).toBeNull()
  })

  it('restores a session whose token is still valid', () => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(anAuthentication()))

    const auth = useAuthStore()

    expect(auth.isAuthenticated).toBe(true)
    expect(auth.session?.email).toBe('demo@agenda.dev')
  })

  it('discards corrupted storage instead of crashing', () => {
    localStorage.setItem(STORAGE_KEY, 'not json')

    const auth = useAuthStore()

    expect(auth.isAuthenticated).toBe(false)
    expect(localStorage.getItem(STORAGE_KEY)).toBeNull()
  })

  it('clears everything on sign out', async () => {
    vi.spyOn(authApi, 'login').mockResolvedValue(anAuthentication())

    const auth = useAuthStore()
    await auth.login({ email: 'demo@agenda.dev', password: 'agenda123' })
    auth.signOut()

    expect(auth.isAuthenticated).toBe(false)
    expect(localStorage.getItem(STORAGE_KEY)).toBeNull()
  })
})
