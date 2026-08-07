import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TaskCreate } from './task-create';

describe('TaskCreate', () => {
  let fixture: ComponentFixture<TaskCreate>;
  let component: TaskCreate;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TaskCreate],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();

    fixture = TestBed.createComponent(TaskCreate);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
  });

  afterEach(() => httpMock.verify());

  it('defaults status to Pending', () => {
    expect(component.form.controls.status.value).toBe('pending');
  });

  it('does not send a request for an invalid form (empty title)', () => {
    component.form.patchValue({ title: '' });

    component.submit();

    httpMock.expectNone('/api/tasks');
  });

  it('submits a valid minimal form to POST /api/tasks with no owner id', () => {
    component.form.patchValue({ title: 'Buy milk' });

    component.submit();

    const req = httpMock.expectOne('/api/tasks');
    expect(req.request.body).toEqual({ title: 'Buy milk', description: null, status: 'pending', dueDate: null });
    expect(req.request.body.userId).toBeUndefined();
    expect(req.request.body.ownerId).toBeUndefined();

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

  it('accepts a past due date', () => {
    component.form.patchValue({ title: 'Old task', dueDate: '2020-01-01' });

    component.submit();

    const req = httpMock.expectOne('/api/tasks');
    expect(req.request.body.dueDate).toBe('2020-01-01T00:00:00.000Z');
    req.flush({
      id: 'task-1',
      title: 'Old task',
      description: null,
      status: 'pending',
      dueDate: '2020-01-01T00:00:00Z',
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z'
    });
  });

  it('emits the server-returned task on success and resets the form', () => {
    let emitted: unknown;
    component.created.subscribe((task) => (emitted = task));
    component.form.patchValue({ title: 'Buy milk' });

    component.submit();
    const serverTask = {
      id: 'task-1',
      title: 'Buy milk',
      description: null,
      status: 'pending',
      dueDate: null,
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z'
    };
    httpMock.expectOne('/api/tasks').flush(serverTask);

    expect(emitted).toEqual(serverTask);
    expect(component.form.controls.title.value).toBe('');
  });

  it('prevents duplicate submissions while a request is in flight', () => {
    component.form.patchValue({ title: 'Buy milk' });

    component.submit();
    component.submit();

    httpMock.expectOne('/api/tasks').flush({
      id: 'task-1',
      title: 'Buy milk',
      description: null,
      status: 'pending',
      dueDate: null,
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z'
    });
  });

  it('preserves entered data and shows an error on failure', () => {
    component.form.patchValue({ title: 'Buy milk', description: 'Important' });

    component.submit();
    httpMock.expectOne('/api/tasks').flush({}, { status: 500, statusText: 'Server Error' });

    expect(component.form.controls.title.value).toBe('Buy milk');
    expect(component.form.controls.description.value).toBe('Important');
    expect(component.pageError()).toBeTruthy();
    expect(component.submitting()).toBe(false);
  });

  it('maps server validation errors to fields when possible', () => {
    component.form.patchValue({ title: 'Buy milk' });

    component.submit();
    httpMock.expectOne('/api/tasks').flush(
      { title: 'Validation failed', errors: { Title: ['Title must not exceed 200 characters.'] } },
      { status: 400, statusText: 'Bad Request' }
    );

    expect(component.form.controls.title.errors?.['server']).toBe('Title must not exceed 200 characters.');
  });
});
