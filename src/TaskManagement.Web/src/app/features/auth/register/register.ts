import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { mapApiError } from '../../../core/api/api-error.mapper';
import { ToastService } from '../../../shared/toast/toast.service';

function passwordsMatchValidator(control: AbstractControl): ValidationErrors | null {
  const password = control.get('password')?.value;
  const confirmPassword = control.get('confirmPassword')?.value;
  return password && confirmPassword && password !== confirmPassword ? { passwordMismatch: true } : null;
}

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './register.html',
  styleUrl: '../../../shared/styles/auth-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class Register {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  readonly form = this.formBuilder.nonNullable.group(
    {
      email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
      password: ['', [Validators.required, Validators.minLength(8)]],
      confirmPassword: ['', [Validators.required]]
    },
    { validators: passwordsMatchValidator }
  );

  readonly submitting = signal(false);
  readonly pageError = signal<string | null>(null);
  readonly showPassword = signal(false);
  readonly showConfirmPassword = signal(false);

  togglePasswordVisibility(): void {
    this.showPassword.update((v) => !v);
  }

  toggleConfirmPasswordVisibility(): void {
    this.showConfirmPassword.update((v) => !v);
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.pageError.set(null);

    const { email, password } = this.form.getRawValue();

    this.auth.register({ email, password }).subscribe({
      next: () => {
        this.submitting.set(false);
        this.toast.success('Account created. Please log in.');
        void this.router.navigate(['/login'], { queryParams: { email } });
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.applyServerError(error);
      }
    });
  }

  private applyServerError(error: unknown): void {
    const apiError = mapApiError(error);

    const emailErrors = apiError.fieldErrors['Email'] ?? apiError.fieldErrors['email'];
    const passwordErrors = apiError.fieldErrors['Password'] ?? apiError.fieldErrors['password'];

    if (error instanceof HttpErrorResponse && error.status === 409) {
      this.form.controls.email.setErrors({ server: apiError.message });
      return;
    }

    if (emailErrors?.length) {
      this.form.controls.email.setErrors({ server: emailErrors[0] });
    }
    if (passwordErrors?.length) {
      this.form.controls.password.setErrors({ server: passwordErrors[0] });
    }

    if (!emailErrors?.length && !passwordErrors?.length) {
      this.pageError.set(apiError.message);
    }
  }
}
