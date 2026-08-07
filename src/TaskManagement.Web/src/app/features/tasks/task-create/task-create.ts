import { ChangeDetectionStrategy, Component, inject, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { mapApiError } from '../../../core/api/api-error.mapper';
import { ToastService } from '../../../shared/toast/toast.service';
import { CreateTaskRequest, TaskResponse, TaskStatus } from '../task.models';
import { TaskService } from '../task.service';

type TaskFormControlName = 'title' | 'description' | 'status' | 'dueDate';

const SERVER_FIELD_TO_CONTROL: Record<string, TaskFormControlName> = {
  Title: 'title',
  title: 'title',
  Description: 'description',
  description: 'description',
  Status: 'status',
  status: 'status',
  DueDate: 'dueDate',
  dueDate: 'dueDate'
};

@Component({
  selector: 'app-task-create',
  imports: [ReactiveFormsModule],
  templateUrl: './task-create.html',
  styleUrl: './task-create.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class TaskCreate {
  private readonly formBuilder = inject(FormBuilder);
  private readonly taskService = inject(TaskService);
  private readonly toast = inject(ToastService);

  readonly created = output<TaskResponse>();

  readonly form = this.formBuilder.nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.maxLength(2000)]],
    status: ['pending' as TaskStatus],
    dueDate: ['']
  });

  readonly submitting = signal(false);
  readonly pageError = signal<string | null>(null);
  readonly expanded = signal(true);

  toggleExpanded(): void {
    this.expanded.update((v) => !v);
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.pageError.set(null);

    this.taskService.create(this.buildRequest()).subscribe({
      next: (task) => {
        this.submitting.set(false);
        this.toast.success('Task created.');
        this.form.reset({ title: '', description: '', status: 'pending', dueDate: '' });
        this.created.emit(task);
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.applyServerError(error);
      }
    });
  }

  private buildRequest(): CreateTaskRequest {
    const raw = this.form.getRawValue();
    return {
      title: raw.title.trim(),
      description: raw.description.trim() ? raw.description.trim() : null,
      status: raw.status,
      dueDate: raw.dueDate ? this.toApiDueDate(raw.dueDate) : null
    };
  }

  // <input type="date"> yields "YYYY-MM-DD"; the API requires an explicit UTC offset.
  private toApiDueDate(dateOnlyValue: string): string {
    return new Date(`${dateOnlyValue}T00:00:00Z`).toISOString();
  }

  private applyServerError(error: unknown): void {
    const apiError = mapApiError(error);
    let mappedAnyField = false;

    for (const [field, messages] of Object.entries(apiError.fieldErrors)) {
      const controlName = SERVER_FIELD_TO_CONTROL[field];
      if (controlName && messages.length > 0) {
        this.form.controls[controlName].setErrors({ server: messages[0] });
        mappedAnyField = true;
      }
    }

    if (!mappedAnyField) {
      this.pageError.set(apiError.message);
    }
  }
}
