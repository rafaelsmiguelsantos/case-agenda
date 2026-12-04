export interface Credentials {
  email: string
  password: string
}

export interface Registration extends Credentials {
  displayName: string
}

export interface Authentication {
  userId: string
  displayName: string
  email: string
  accessToken: string
  expiresAtUtc: string
}

/** The session as the SPA stores it; the token never leaves this shape. */
export interface Session {
  userId: string
  displayName: string
  email: string
  accessToken: string
  expiresAtUtc: string
}
