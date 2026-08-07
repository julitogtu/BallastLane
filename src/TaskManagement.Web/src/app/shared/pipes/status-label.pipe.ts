import { Pipe, PipeTransform } from '@angular/core';
import { TaskStatus } from '../../features/tasks/task.models';

const STATUS_LABELS: Record<TaskStatus, string> = {
  pending: 'Pending',
  inProgress: 'In Progress',
  completed: 'Completed'
};

@Pipe({ name: 'statusLabel' })
export class StatusLabelPipe implements PipeTransform {
  transform(value: TaskStatus): string {
    return STATUS_LABELS[value] ?? value;
  }
}
