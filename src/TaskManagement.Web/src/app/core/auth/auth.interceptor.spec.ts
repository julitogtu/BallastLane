import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { AuthService } from './auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let authService: AuthService;
  let router: Router;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([])
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    authService = TestBed.inject(AuthService);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    sessionStorage.clear();
  });

  function establishSession(): void {
    const expiresAtUtc = new Date(Date.now() + 3_600_000).toISOString();
    authService.login({ email: 'user@example.com', password: 'Password1' }).subscribe();
    httpMock.expectOne('/api/auth/login').flush({ accessToken: 'token-value', expiresAtUtc });
  }

  it('attaches the bearer token to configured API requests', () => {
    establishSession();

    http.get('/api/tasks').subscribe();

    const req = httpMock.expectOne('/api/tasks');
    expect(req.request.headers.get('Authorization')).toBe('Bearer token-value');
  });

  it('does not attach a token when unauthenticated', () => {
    http.get('/api/tasks').subscribe();

    const req = httpMock.expectOne('/api/tasks');
    expect(req.request.headers.has('Authorization')).toBe(false);
  });

  it('does not attach the token to a URL outside the configured API base', () => {
    establishSession();

    http.get('https://third-party.example.com/data').subscribe();

    const req = httpMock.expectOne('https://third-party.example.com/data');
    expect(req.request.headers.has('Authorization')).toBe(false);
  });

  it('clears the session and redirects to /login with a return URL on a 401 from the API', () => {
    establishSession();
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    http.get('/api/tasks').subscribe({ error: () => undefined });

    httpMock.expectOne('/api/tasks').flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(authService.isAuthenticated()).toBe(false);
    expect(navigateSpy).toHaveBeenCalledWith(['/login'], expect.objectContaining({ queryParams: expect.anything() }));
  });

  it('does not clear the session on a 401 from an unrelated URL', () => {
    establishSession();
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    http.get('https://third-party.example.com/data').subscribe({ error: () => undefined });
    httpMock
      .expectOne('https://third-party.example.com/data')
      .flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(authService.isAuthenticated()).toBe(true);
    expect(navigateSpy).not.toHaveBeenCalled();
  });
});
