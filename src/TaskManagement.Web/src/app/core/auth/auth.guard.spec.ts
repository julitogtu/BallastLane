import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, UrlTree } from '@angular/router';
import { AuthService } from './auth.service';
import { anonymousGuard, authGuard, homeRedirectGuard } from './auth.guard';

describe('auth guards', () => {
  let router: Router;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    router = TestBed.inject(Router);
  });

  afterEach(() => sessionStorage.clear());

  // sessionStorage must be populated BEFORE AuthService is first injected, since it reads
  // storage once in its constructor and TestBed.inject() returns the same cached instance.
  function establishSession(): void {
    const expiresAtUtc = new Date(Date.now() + 3_600_000).toISOString();
    sessionStorage.setItem(
      'ballastlane.session',
      JSON.stringify({ accessToken: 'token-value', expiresAtUtc })
    );
    TestBed.inject(AuthService);
  }

  describe('authGuard', () => {
    it('allows navigation when authenticated', () => {
      establishSession();

      const result = TestBed.runInInjectionContext(() =>
        authGuard({} as never, { url: '/tasks' } as never)
      );

      expect(result).toBe(true);
    });

    it('redirects to /login and preserves the intended return URL when anonymous', () => {
      const result = TestBed.runInInjectionContext(() =>
        authGuard({} as never, { url: '/tasks' } as never)
      ) as UrlTree;

      expect(result).toBeInstanceOf(UrlTree);
      expect(router.serializeUrl(result)).toBe('/login?returnUrl=%2Ftasks');
    });
  });

  describe('anonymousGuard', () => {
    it('allows navigation when not authenticated', () => {
      const result = TestBed.runInInjectionContext(() => anonymousGuard({} as never, {} as never));
      expect(result).toBe(true);
    });

    it('redirects an already-authenticated user to /tasks', () => {
      establishSession();

      const result = TestBed.runInInjectionContext(() =>
        anonymousGuard({} as never, {} as never)
      ) as UrlTree;

      expect(result).toBeInstanceOf(UrlTree);
      expect(router.serializeUrl(result)).toBe('/tasks');
    });
  });

  describe('homeRedirectGuard', () => {
    it('redirects to /login when anonymous', () => {
      const result = TestBed.runInInjectionContext(() =>
        homeRedirectGuard({} as never, {} as never)
      ) as UrlTree;

      expect(router.serializeUrl(result)).toBe('/login');
    });

    it('redirects to /tasks when authenticated', () => {
      establishSession();

      const result = TestBed.runInInjectionContext(() =>
        homeRedirectGuard({} as never, {} as never)
      ) as UrlTree;

      expect(router.serializeUrl(result)).toBe('/tasks');
    });
  });
});
