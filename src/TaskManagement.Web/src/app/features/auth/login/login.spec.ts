import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { Redirect } from '../../../shared/redirect/redirect';
import { Login } from './login';

describe('Login', () => {
  let fixture: ComponentFixture<Login>;
  let component: Login;
  let httpMock: HttpTestingController;
  let router: Router;

  function createComponent(queryParams: Record<string, string> = {}): void {
    TestBed.configureTestingModule({
      imports: [Login],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'tasks', component: Redirect }]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap(queryParams) } }
        }
      ]
    });

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    fixture.detectChanges();
  }

  afterEach(() => httpMock.verify());

  it('prefills the email from the query parameter, if present', () => {
    createComponent({ email: 'prefilled@example.com' });

    expect(component.form.controls.email.value).toBe('prefilled@example.com');
  });

  it('does not send a request for an invalid form', () => {
    createComponent();

    component.submit();

    httpMock.expectNone('/api/auth/login');
  });

  it('submits credentials to POST /api/auth/login', () => {
    createComponent();
    component.form.setValue({ email: 'user@example.com', password: 'Password1' });

    component.submit();

    const req = httpMock.expectOne('/api/auth/login');
    expect(req.request.body).toEqual({ email: 'user@example.com', password: 'Password1' });
    req.flush({ accessToken: 'token-value', expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString() });
  });

  it('navigates to /tasks on successful login when there is no return URL', () => {
    createComponent();
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    component.form.setValue({ email: 'user@example.com', password: 'Password1' });

    component.submit();
    httpMock
      .expectOne('/api/auth/login')
      .flush({ accessToken: 'token-value', expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString() });

    expect(navigateSpy).toHaveBeenCalledWith('/tasks');
  });

  it('navigates to the preserved return URL on successful login', () => {
    createComponent({ returnUrl: '/tasks?foo=bar' });
    const navigateSpy = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    component.form.setValue({ email: 'user@example.com', password: 'Password1' });

    component.submit();
    httpMock
      .expectOne('/api/auth/login')
      .flush({ accessToken: 'token-value', expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString() });

    expect(navigateSpy).toHaveBeenCalledWith('/tasks?foo=bar');
  });

  it('shows a generic invalid-credentials message on 401 without disclosing which field was wrong', () => {
    createComponent();
    component.form.setValue({ email: 'user@example.com', password: 'WrongPassword' });

    component.submit();
    httpMock.expectOne('/api/auth/login').flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(component.pageError()).toBe('Invalid email or password.');
  });

  it('keeps the user on the login page and shows a retryable error on network/server failure', () => {
    createComponent();
    component.form.setValue({ email: 'user@example.com', password: 'Password1' });

    component.submit();
    httpMock.expectOne('/api/auth/login').error(new ProgressEvent('error'), { status: 0, statusText: 'Unknown' });

    expect(component.pageError()).toBeTruthy();
    expect(component.submitting()).toBe(false);
  });

  it('prevents duplicate submissions while a request is in flight', () => {
    createComponent();
    component.form.setValue({ email: 'user@example.com', password: 'Password1' });

    component.submit();
    component.submit();

    httpMock
      .expectOne('/api/auth/login')
      .flush({ accessToken: 'token-value', expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString() });
  });
});
