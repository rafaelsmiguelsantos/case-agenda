import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import { authApi } from '@/services/authApi'
import { configureHttpClient, toApiFailure } from '@/services/httpClient'
import type { Credentials, Registration, Session } from '@/types/auth'
import type { ApiFailure } from '@/types/problem'

const STORAGE_KEY = 'agenda.session'

function readStoredSession(): Session | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    if (!raw) return null

    const session = JSON.parse(raw) as Session

    // A token that has already expired is worse than no token: drop it now so
    // the app shows the sign-in screen instead of a wall of 401s.
    if (new Date(session.expiresAtUtc).getTime() <= Date.now()) {
      localStorage.removeItem(STORAGE_KEY)
      return null
    }

    return session
  } catch {
    localStorage.removeItem(STORAGE_KEY)
    return null
  }
}

export const useAuthStore = defineStore('auth', () => {
  const session = ref<Session | null>(readStoredSession())
  const busy = ref(false)
  const failure = ref<ApiFailure | null>(null)

  const isAuthenticated = computed(() => session.value !== null)
  const displayName = computed(() => session.value?.displayName ?? '')
  const initials = computed(() =>
    displayName.value
      .split(' ')
      .filter(Boolean)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join(''),
  )

  function persist(next: Session | null): void {
    session.value = next

    if (next) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(next))
    } else {
      localStorage.removeItem(STORAGE_KEY)
    }
  }

  async function run(action: () => Promise<Session>): Promise<boolean> {
    busy.value = true
    failure.value = null

    try {
      persist(await action())
      return true
    } catch (error) {
      failure.value = toApiFailure(error)
      return false
    } finally {
      busy.value = false
    }
  }

  const login = (credentials: Credentials) => run(() => authApi.login(credentials))

  const register = (registration: Registration) => run(() => authApi.register(registration))

  function signOut(): void {
    persist(null)
    failure.value = null
  }

  /** Wires the token into the HTTP client. Called once, from main.ts. */
  function attachToHttpClient(): void {
    configureHttpClient({
      token: () => session.value?.accessToken ?? null,
      unauthorized: () => persist(null),
    })
  }

  return {
    session,
    busy,
    failure,
    isAuthenticated,
    displayName,
    initials,
    login,
    register,
    signOut,
    attachToHttpClient,
  }
})
