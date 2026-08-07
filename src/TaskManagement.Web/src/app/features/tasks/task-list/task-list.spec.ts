import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TaskSummary } from '../task.models';
import { TaskList } from './task-list';

const SAMPLE_TASK: TaskSummary = {
  id: 'task-1',
  title: 'Buy milk',
  status: 'pending',
  dueDate: null,
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z'
};

describe('TaskList', () => {
  let fixture: ComponentFixture<TaskList>;
  let component: TaskList;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskList],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])]
    }).compileComponents();

    fixture = TestBed.createComponent(TaskList);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('requests the task list automatically on creation, with no userId parameter', () => {
    fixture.detectChanges();

    const req = httpMock.expectOne('/api/tasks');
    expect(req.request.params.has('userId')).toBe(false);
    req.flush({ items: [], page: 1, pageSize: 20, totalCount: 0 });
  });

  it('starts in the loading state', () => {
    fixture.detectChanges();
    expect(component.state()).toBe('loading');
    httpMock.expectOne('/api/tasks').flush({ items: [], page: 1, pageSize: 20, totalCount: 0 });
  });

  it('shows the empty state when there are no tasks', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/tasks').flush({ items: [], page: 1, pageSize: 20, totalCount: 0 });

    expect(component.state()).toBe('empty');
  });

  it('shows the loaded state with tasks when the list is non-empty', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/tasks').flush({ items: [SAMPLE_TASK], page: 1, pageSize: 20, totalCount: 1 });

    expect(component.state()).toBe('loaded');
    expect(component.tasks()).toEqual([SAMPLE_TASK]);
  });

  it('shows the failure state with a retry action on load error', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/tasks').flush({}, { status: 500, statusText: 'Server Error' });

    expect(component.state()).toBe('error');
    expect(component.loadError()).toBeTruthy();
  });

  it('retries the load when Retry/load is invoked again', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/tasks').flush({}, { status: 500, statusText: 'Server Error' });

    component.load();

    httpMock.expectOne('/api/tasks').flush({ items: [SAMPLE_TASK], page: 1, pageSize: 20, totalCount: 1 });
    expect(component.state()).toBe('loaded');
  });

  it('inserts a newly created task into the grid without reloading', () => {
    fixture.detectChanges();
    httpMock.expectOne('/api/tasks').flush({ items: [], page: 1, pageSize: 20, totalCount: 0 });

    component.onTaskCreated({
      id: 'task-2',
      title: 'New task',
      description: null,
      status: 'pending',
      dueDate: null,
      createdAt: '2026-01-02T00:00:00Z',
      updatedAt: '2026-01-02T00:00:00Z'
    });

    expect(component.state()).toBe('loaded');
    expect(component.tasks().some((t) => t.id === 'task-2')).toBe(true);
    httpMock.expectNone('/api/tasks');
  });

  describe('delete', () => {
    beforeEach(() => {
      fixture.detectChanges();
      httpMock.expectOne('/api/tasks').flush({ items: [SAMPLE_TASK], page: 1, pageSize: 20, totalCount: 1 });
    });

    it('sends no request when cancelling the confirmation', () => {
      component.requestDelete('task-1');
      component.cancelDelete();

      httpMock.expectNone('/api/tasks/task-1');
      expect(component.confirmingDeleteId()).toBeNull();
    });

    it('sends exactly one delete request for the selected task id when confirmed', () => {
      component.requestDelete('task-1');
      component.confirmDelete('task-1');

      httpMock.expectOne({ url: '/api/tasks/task-1', method: 'DELETE' });
    });

    it('keeps the row until the server confirms deletion', () => {
      component.requestDelete('task-1');
      component.confirmDelete('task-1');

      expect(component.tasks().some((t) => t.id === 'task-1')).toBe(true);
      httpMock.expectOne('/api/tasks/task-1').flush(null, { status: 204, statusText: 'No Content' });
    });

    it('removes only the selected row on successful deletion', () => {
      component.requestDelete('task-1');
      component.confirmDelete('task-1');
      httpMock.expectOne('/api/tasks/task-1').flush(null, { status: 204, statusText: 'No Content' });

      expect(component.tasks().some((t) => t.id === 'task-1')).toBe(false);
      expect(component.state()).toBe('empty');
    });

    it('removes a stale row and does not error on a 404', () => {
      component.requestDelete('task-1');
      component.confirmDelete('task-1');
      httpMock.expectOne('/api/tasks/task-1').flush({}, { status: 404, statusText: 'Not Found' });

      expect(component.tasks().some((t) => t.id === 'task-1')).toBe(false);
    });

    it('retains the row and reports an error on a failed deletion', () => {
      component.requestDelete('task-1');
      component.confirmDelete('task-1');
      httpMock.expectOne('/api/tasks/task-1').flush({}, { status: 500, statusText: 'Server Error' });

      expect(component.tasks().some((t) => t.id === 'task-1')).toBe(true);
      expect(component.rowErrors()['task-1']).toBeTruthy();
    });

    it('prevents concurrent delete clicks for the same row', () => {
      component.requestDelete('task-1');
      component.confirmDelete('task-1');
      component.confirmDelete('task-1');

      httpMock.expectOne('/api/tasks/task-1').flush(null, { status: 204, statusText: 'No Content' });
    });

    it('does not block deletion of an unrelated row while one delete is in flight', () => {
      component.tasks.set([
        SAMPLE_TASK,
        { ...SAMPLE_TASK, id: 'task-2', title: 'Second task' }
      ]);

      component.requestDelete('task-1');
      component.confirmDelete('task-1');
      component.requestDelete('task-2');
      component.confirmDelete('task-2');

      httpMock.expectOne('/api/tasks/task-1').flush(null, { status: 204, statusText: 'No Content' });
      httpMock.expectOne('/api/tasks/task-2').flush(null, { status: 204, statusText: 'No Content' });

      expect(component.tasks().length).toBe(0);
    });
  });
});
