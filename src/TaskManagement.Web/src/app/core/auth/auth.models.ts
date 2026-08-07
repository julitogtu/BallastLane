export interface RegisterRequest {
  readonly email: string;
  readonly password: string;
}

export interface RegisterResponse {
  readonly id: string;
  readonly email: string;
}

export interface LoginRequest {
  readonly email: string;
  readonly password: string;
}

export interface LoginResponse {
  readonly accessToken: string;
  readonly expiresAtUtc: string;
}

export interface AuthSession {
  readonly accessToken: string;
  readonly expiresAtUtc: string;
  readonly email: string;
}
