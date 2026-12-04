import { http } from './httpClient'
import type { Authentication, Credentials, Registration } from '@/types/auth'

export const authApi = {
  async login(credentials: Credentials): Promise<Authentication> {
    const { data } = await http.post<Authentication>('/api/auth/login', credentials)
    return data
  },

  async register(registration: Registration): Promise<Authentication> {
    const { data } = await http.post<Authentication>('/api/auth/register', registration)
    return data
  },

  /** Cheap probe used at startup to decide whether a stored token still works. */
  async me(): Promise<{ userId: string; email: string }> {
    const { data } = await http.get<{ userId: string; email: string }>('/api/auth/me')
    return data
  },
}
