import { HttpErrorResponse } from '@angular/common/http';

export interface ApiError {
  readonly status: number;
  readonly message: string;
  readonly fieldErrors: Readonly<Record<string, readonly string[]>>;
}

interface ProblemDetailsBody {
  readonly title?: string;
  readonly detail?: string;
  readonly errors?: Record<string, readonly string[]>;
}

const NETWORK_ERROR_MESSAGE = 'Unable to reach the server. Check your connection and try again.';
const GENERIC_ERROR_MESSAGE = 'The request could not be completed. Please try again.';

// The single focused mapper for the backend's ProblemDetails / ValidationProblemDetails (RFC 9457)
// error contracts. Never surfaces stack traces, raw response bodies, or internal identifiers.
export function mapApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: -1, message: GENERIC_ERROR_MESSAGE, fieldErrors: {} };
  }

  if (error.status === 0) {
    return { status: 0, message: NETWORK_ERROR_MESSAGE, fieldErrors: {} };
  }

  const body = isProblemDetailsBody(error.error) ? error.error : undefined;
  const fieldErrors = body?.errors ?? {};
  const message = body?.detail ?? body?.title ?? GENERIC_ERROR_MESSAGE;

  return { status: error.status, message, fieldErrors };
}

function isProblemDetailsBody(value: unknown): value is ProblemDetailsBody {
  return typeof value === 'object' && value !== null;
}
