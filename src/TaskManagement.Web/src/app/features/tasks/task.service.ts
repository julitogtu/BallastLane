import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../../core/api/api.config';
import { CreateTaskRequest, TaskListResponse, TaskResponse } from './task.models';

@Injectable({ providedIn: 'root' })
export class TaskService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = inject(API_BASE_URL);

  // No userId is ever sent; the backend derives ownership from the authenticated request.
  list(): Observable<TaskListResponse> {
    return this.http.get<TaskListResponse>(`${this.apiBaseUrl}/tasks`);
  }

  create(request: CreateTaskRequest): Observable<TaskResponse> {
    return this.http.post<TaskResponse>(`${this.apiBaseUrl}/tasks`, request);
  }

  delete(taskId: string): Observable<void> {
    return this.http.delete<void>(`${this.apiBaseUrl}/tasks/${taskId}`);
  }
}
