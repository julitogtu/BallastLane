import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TaskService } from './task.service';

describe('TaskService', () => {
  let service: TaskService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(TaskService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('requests the task list from GET /api/tasks with no userId parameter', () => {
    service.list().subscribe();

    const req = httpMock.expectOne('/api/tasks');
    expect(req.request.method).toBe('GET');
    expect(req.request.params.has('userId')).toBe(false);

    req.flush({ items: [], page: 1, pageSize: 20, totalCount: 0 });
  });

  it('maps the list response body through unchanged', () => {
    const response = {
      items: [
        {
          id: 'task-1',
          title: 'Buy milk',
          status: 'pending',
          dueDate: null,
          createdAt: '2026-01-01T00:00:00Z',
          updatedAt: '2026-01-01T00:00:00Z'
        }
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1
    };
    let result: unknown;

    service.list().subscribe((r) => (result = r));
    httpMock.expectOne('/api/tasks').flush(response);

    expect(result).toEqual(response);
  });

  it('sends a create request to POST /api/tasks with the task fields and no owner id', () => {
    const request = { title: 'Buy milk', description: null, status: 'pending' as const, dueDate: null };

    service.create(request).subscribe();

    const req = httpMock.expectOne('/api/tasks');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    expect(req.request.body.userId).toBeUndefined();

    req.flush({
      id: 'task-1',
      title: 'Buy milk',
      description: null,
      status: 'pending',
      dueDate: null,
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z'
    });
  });

  it('sends a delete request to DELETE /api/tasks/{id}', () => {
    service.delete('task-1').subscribe();

    const req = httpMock.expectOne('/api/tasks/task-1');
    expect(req.request.method).toBe('DELETE');

    req.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('propagates an error response for a failed delete', () => {
    let caughtStatus: number | undefined;

    service.delete('unknown-id').subscribe({
      error: (err) => (caughtStatus = err.status)
    });

    httpMock.expectOne('/api/tasks/unknown-id').flush({}, { status: 404, statusText: 'Not Found' });

    expect(caughtStatus).toBe(404);
  });
});
