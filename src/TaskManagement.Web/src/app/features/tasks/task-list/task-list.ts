import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { mapApiError } from '../../../core/api/api-error.mapper';
import { Header } from '../../../shared/header/header';
import { StatusLabelPipe } from '../../../shared/pipes/status-label.pipe';
import { UtcDatePipe } from '../../../shared/pipes/utc-date.pipe';
import { ToastService } from '../../../shared/toast/toast.service';
import { TaskCreate } from '../task-create/task-create';
import { TaskResponse, TaskSummary } from '../task.models';
import { TaskService } from '../task.service';

type GridState = 'loading' | 'loaded' | 'empty' | 'error';

@Component({
  selector: 'app-task-list',
  imports: [Header, TaskCreate, StatusLabelPipe, UtcDatePipe],
  templateUrl: './task-list.html',
  styleUrl: './task-list.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class TaskList {
  private readonly taskService = inject(TaskService);
  private readonly toast = inject(ToastService);

  readonly state = signal<GridState>('loading');
  readonly tasks = signal<readonly TaskSummary[]>([]);
  readonly loadError = signal<string | null>(null);

  readonly confirmingDeleteId = signal<string | null>(null);
  private readonly deletingIds = signal<ReadonlySet<string>>(new Set());
  readonly rowErrors = signal<Readonly<Record<string, string>>>({});

  constructor() {
    this.load();
  }

  load(): void {
    this.state.set('loading');
    this.loadError.set(null);

    this.taskService.list().subscribe({
      next: (response) => {
        this.tasks.set(response.items);
        this.state.set(response.items.length === 0 ? 'empty' : 'loaded');
      },
      error: (error: unknown) => {
        this.loadError.set(mapApiError(error).message);
        this.state.set('error');
      }
    });
  }

  onTaskCreated(task: TaskResponse): void {
    const summary: TaskSummary = {
      id: task.id,
      title: task.title,
      status: task.status,
      dueDate: task.dueDate,
      createdAt: task.createdAt,
      updatedAt: task.updatedAt
    };
    this.tasks.update((current) => [summary, ...current]);
    this.state.set('loaded');
  }

  isDeleting(taskId: string): boolean {
    return this.deletingIds().has(taskId);
  }

  requestDelete(taskId: string): void {
    this.confirmingDeleteId.set(taskId);
  }

  cancelDelete(): void {
    this.confirmingDeleteId.set(null);
  }

  confirmDelete(taskId: string): void {
    if (this.isDeleting(taskId)) {
      return;
    }

    this.setDeleting(taskId, true);
    this.clearRowError(taskId);

    this.taskService.delete(taskId).subscribe({
      next: () => this.onDeleteSucceeded(taskId),
      error: (error: unknown) => this.onDeleteFailed(taskId, error)
    });
  }

  private onDeleteSucceeded(taskId: string): void {
    this.setDeleting(taskId, false);
    this.confirmingDeleteId.set(null);
    this.removeTask(taskId);
    this.toast.success('Task deleted.');
  }

  private onDeleteFailed(taskId: string, error: unknown): void {
    this.setDeleting(taskId, false);

    if (error instanceof HttpErrorResponse && error.status === 404) {
      this.confirmingDeleteId.set(null);
      this.removeTask(taskId);
      this.toast.error('This task no longer exists.');
      return;
    }

    this.setRowError(taskId, mapApiError(error).message);
  }

  private removeTask(taskId: string): void {
    this.tasks.update((current) => current.filter((t) => t.id !== taskId));
    if (this.tasks().length === 0) {
      this.state.set('empty');
    }
  }

  private setDeleting(taskId: string, deleting: boolean): void {
    this.deletingIds.update((current) => {
      const next = new Set(current);
      if (deleting) {
        next.add(taskId);
      } else {
        next.delete(taskId);
      }
      return next;
    });
  }

  private setRowError(taskId: string, message: string): void {
    this.rowErrors.update((current) => ({ ...current, [taskId]: message }));
  }

  private clearRowError(taskId: string): void {
    this.rowErrors.update((current) => {
      if (!(taskId in current)) {
        return current;
      }
      const next = { ...current };
      delete next[taskId];
      return next;
    });
  }
}
