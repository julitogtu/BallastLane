import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { parseUtcDate } from '../utc-date';
import { API_BASE_URL } from '../api/api.config';
import {
  AuthSession,
  LoginRequest,
  LoginResponse,
  RegisterRequest,
  RegisterResponse
} from './auth.models';

// Session persistence uses sessionStorage only (never localStorage), and only to satisfy the
// page-reload requirement; it is cleared on logout, expiration, and any backend 401.
const SESSION_STORAGE_KEY = 'ballastlane.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  private readonly session = signal<AuthSession | null>(this.restoreSession());

  readonly isAuthenticated = computed(() => this.session() !== null);
  readonly accessToken = computed(() => this.session()?.accessToken ?? null);
  readonly email = computed(() => this.session()?.email ?? null);

  register(request: RegisterRequest): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>(`${this.apiBaseUrl}/auth/register`, request);
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${this.apiBaseUrl}/auth/login`, request)
      .pipe(tap((response) => this.establishSession(response, request.email)));
  }

  logout(): void {
    this.session.set(null);
    sessionStorage.removeItem(SESSION_STORAGE_KEY);
  }

  private establishSession(response: LoginResponse, email: string): void {
    const session: AuthSession = {
      accessToken: response.accessToken,
      expiresAtUtc: response.expiresAtUtc,
      email
    };
    this.session.set(session);
    sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
  }

  private restoreSession(): AuthSession | null {
    const raw = sessionStorage.getItem(SESSION_STORAGE_KEY);
    if (!raw) {
      return null;
    }

    const session = this.parseStoredSession(raw);
    if (session && this.isUnexpired(session)) {
      return session;
    }

    sessionStorage.removeItem(SESSION_STORAGE_KEY);
    return null;
  }

  private parseStoredSession(raw: string): AuthSession | null {
    try {
      const parsed = JSON.parse(raw) as Partial<AuthSession>;
      if (typeof parsed.accessToken === 'string' && typeof parsed.expiresAtUtc === 'string') {
        return {
          accessToken: parsed.accessToken,
          expiresAtUtc: parsed.expiresAtUtc,
          email: typeof parsed.email === 'string' ? parsed.email : ''
        };
      }
      return null;
    } catch {
      return null;
    }
  }

  private isUnexpired(session: AuthSession): boolean {
    return parseUtcDate(session.expiresAtUtc).getTime() > Date.now();
  }
}
