export type TaskStatus = 'pending' | 'inProgress' | 'completed';

export interface TaskSummary {
  readonly id: string;
  readonly title: string;
  readonly status: TaskStatus;
  readonly dueDate: string | null;
  readonly createdAt: string;
  readonly updatedAt: string;
}

export interface TaskListResponse {
  readonly items: readonly TaskSummary[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
}

export interface CreateTaskRequest {
  readonly title: string;
  readonly description: string | null;
  readonly status: TaskStatus | null;
  readonly dueDate: string | null;
}

export interface TaskResponse {
  readonly id: string;
  readonly title: string;
  readonly description: string | null;
  readonly status: TaskStatus;
  readonly dueDate: string | null;
  readonly createdAt: string;
  readonly updatedAt: string;
}
