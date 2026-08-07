import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

const SESSION_STORAGE_KEY = 'ballastlane.session';

describe('AuthService', () => {
  let httpMock: HttpTestingController;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  // sessionStorage state must be set up BEFORE this runs — AuthService reads it once, in its
  // constructor, and TestBed.inject() returns the same cached instance on repeat calls.
  function createService(): AuthService {
    return TestBed.inject(AuthService);
  }

  it('starts unauthenticated when there is no stored session', () => {
    const service = createService();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.accessToken()).toBeNull();
  });

  it('sends a registration request to /api/auth/register with the email and password', () => {
    const service = createService();

    service.register({ email: 'user@example.com', password: 'Password1' }).subscribe();

    const req = httpMock.expectOne('/api/auth/register');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ email: 'user@example.com', password: 'Password1' });
    req.flush({ id: 'user-id', email: 'user@example.com' });
  });

  it('sends a login request and establishes an authenticated session on success', () => {
    const service = createService();
    const expiresAtUtc = new Date(Date.now() + 3_600_000).toISOString();

    service.login({ email: 'user@example.com', password: 'Password1' }).subscribe();

    const req = httpMock.expectOne('/api/auth/login');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ email: 'user@example.com', password: 'Password1' });
    req.flush({ accessToken: 'token-value', expiresAtUtc });

    expect(service.isAuthenticated()).toBe(true);
    expect(service.accessToken()).toBe('token-value');
  });

  it('persists the session to sessionStorage, never localStorage', () => {
    const service = createService();
    const expiresAtUtc = new Date(Date.now() + 3_600_000).toISOString();

    service.login({ email: 'user@example.com', password: 'Password1' }).subscribe();
    httpMock.expectOne('/api/auth/login').flush({ accessToken: 'token-value', expiresAtUtc });

    expect(sessionStorage.getItem(SESSION_STORAGE_KEY)).toContain('token-value');
    expect(localStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('clears the session on logout', () => {
    const service = createService();
    const expiresAtUtc = new Date(Date.now() + 3_600_000).toISOString();
    service.login({ email: 'user@example.com', password: 'Password1' }).subscribe();
    httpMock.expectOne('/api/auth/login').flush({ accessToken: 'token-value', expiresAtUtc });

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.accessToken()).toBeNull();
    expect(sessionStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('restores a valid session from sessionStorage on construction (page reload)', () => {
    const expiresAtUtc = new Date(Date.now() + 3_600_000).toISOString();
    sessionStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({ accessToken: 'restored-token', expiresAtUtc })
    );

    const service = createService();

    expect(service.isAuthenticated()).toBe(true);
    expect(service.accessToken()).toBe('restored-token');
  });

  it('discards and clears an expired stored session', () => {
    const expiredAtUtc = new Date(Date.now() - 1_000).toISOString();
    sessionStorage.setItem(
      SESSION_STORAGE_KEY,
      JSON.stringify({ accessToken: 'expired-token', expiresAtUtc: expiredAtUtc })
    );

    const service = createService();

    expect(service.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('discards malformed stored session data without throwing', () => {
    sessionStorage.setItem(SESSION_STORAGE_KEY, 'not-json');

    expect(() => createService()).not.toThrow();
    expect(createService().isAuthenticated()).toBe(false);
  });
});
