import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Redirect } from '../../../shared/redirect/redirect';
import { Register } from './register';

describe('Register', () => {
  let fixture: ComponentFixture<Register>;
  let component: Register;
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [Register],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'login', component: Redirect }])
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Register);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    fixture.detectChanges();
  });

  afterEach(() => httpMock.verify());

  function fillForm(email: string, password: string, confirmPassword: string): void {
    component.form.setValue({ email, password, confirmPassword });
  }

  it('does not send a request for an invalid form', () => {
    fillForm('not-an-email', 'short', 'short');

    component.submit();

    httpMock.expectNone('/api/auth/register');
  });

  it('marks fields as touched so validation messages show after a blocked submit', () => {
    component.submit();

    expect(component.form.controls.email.touched).toBe(true);
    expect(component.form.controls.password.touched).toBe(true);
  });

  it('flags a password/confirmation mismatch without contacting the server', () => {
    fillForm('user@example.com', 'Password1', 'Different1');

    expect(component.form.errors?.['passwordMismatch']).toBe(true);
    component.submit();
    httpMock.expectNone('/api/auth/register');
  });

  it('submits a valid form to POST /api/auth/register without a confirmPassword field', () => {
    fillForm('user@example.com', 'Password1', 'Password1');

    component.submit();

    const req = httpMock.expectOne('/api/auth/register');
    expect(req.request.body).toEqual({ email: 'user@example.com', password: 'Password1' });
    expect(req.request.body.confirmPassword).toBeUndefined();
    req.flush({ id: 'user-1', email: 'user@example.com' });
  });

  it('navigates to /login on successful registration', () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fillForm('user@example.com', 'Password1', 'Password1');

    component.submit();
    httpMock.expectOne('/api/auth/register').flush({ id: 'user-1', email: 'user@example.com' });

    expect(navigateSpy).toHaveBeenCalledWith(['/login'], { queryParams: { email: 'user@example.com' } });
  });

  it('prevents duplicate submissions while a request is in flight', () => {
    fillForm('user@example.com', 'Password1', 'Password1');

    component.submit();
    component.submit();

    httpMock.expectOne('/api/auth/register').flush({ id: 'user-1', email: 'user@example.com' });
  });

  it('shows the server-supplied message on a 409 duplicate-email conflict', () => {
    fillForm('existing@example.com', 'Password1', 'Password1');

    component.submit();
    httpMock.expectOne('/api/auth/register').flush(
      { title: 'Conflict', detail: 'A user with this email already exists.' },
      { status: 409, statusText: 'Conflict' }
    );

    expect(component.form.controls.email.errors?.['server']).toBe('A user with this email already exists.');
  });

  it('maps server validation errors to fields when possible', () => {
    fillForm('user@example.com', 'Password1', 'Password1');

    component.submit();
    httpMock.expectOne('/api/auth/register').flush(
      { title: 'Validation failed', errors: { Password: ['Password is too weak.'] } },
      { status: 400, statusText: 'Bad Request' }
    );

    expect(component.form.controls.password.errors?.['server']).toBe('Password is too weak.');
  });

  it('shows a page-level error for unmapped server failures', () => {
    fillForm('user@example.com', 'Password1', 'Password1');

    component.submit();
    httpMock.expectOne('/api/auth/register').flush({}, { status: 500, statusText: 'Server Error' });

    expect(component.pageError()).toBeTruthy();
  });

  it('re-enables the submit button after a failure', () => {
    fillForm('user@example.com', 'Password1', 'Password1');

    component.submit();
    httpMock.expectOne('/api/auth/register').flush({}, { status: 500, statusText: 'Server Error' });

    expect(component.submitting()).toBe(false);
  });
});
