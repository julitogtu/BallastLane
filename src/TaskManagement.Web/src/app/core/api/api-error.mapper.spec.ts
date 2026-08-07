import { HttpErrorResponse } from '@angular/common/http';
import { mapApiError } from './api-error.mapper';

describe('mapApiError', () => {
  it('maps a network error (status 0) to a retryable network message', () => {
    const error = new HttpErrorResponse({ status: 0 });

    const result = mapApiError(error);

    expect(result.status).toBe(0);
    expect(result.message).toContain('reach the server');
    expect(result.fieldErrors).toEqual({});
  });

  it('maps a ValidationProblemDetails body to field errors', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'One or more validation errors occurred.',
        errors: { Title: ["'Title' must not be empty."] }
      }
    });

    const result = mapApiError(error);

    expect(result.status).toBe(400);
    expect(result.fieldErrors['Title']).toEqual(["'Title' must not be empty."]);
  });

  it('prefers "detail" over "title" for the page-level message when both are present', () => {
    const error = new HttpErrorResponse({
      status: 409,
      error: { title: 'Conflict', detail: 'A user with this email already exists.' }
    });

    const result = mapApiError(error);

    expect(result.message).toBe('A user with this email already exists.');
  });

  it('falls back to "title" when there is no "detail"', () => {
    const error = new HttpErrorResponse({
      status: 404,
      error: { title: 'Not Found' }
    });

    const result = mapApiError(error);

    expect(result.message).toBe('Not Found');
  });

  it('falls back to a generic message when the body has neither title nor detail', () => {
    const error = new HttpErrorResponse({ status: 500, error: {} });

    const result = mapApiError(error);

    expect(result.message).toContain('could not be completed');
  });

  it('handles a non-HttpErrorResponse value defensively', () => {
    const result = mapApiError(new Error('unexpected'));

    expect(result.status).toBe(-1);
    expect(result.fieldErrors).toEqual({});
  });
});
