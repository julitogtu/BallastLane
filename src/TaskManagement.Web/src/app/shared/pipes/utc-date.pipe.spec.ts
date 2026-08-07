import { TestBed } from '@angular/core/testing';
import { UtcDatePipe } from './utc-date.pipe';

describe('UtcDatePipe', () => {
  let pipe: UtcDatePipe;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    pipe = TestBed.runInInjectionContext(() => new UtcDatePipe());
  });

  it('returns an em dash for a null value', () => {
    expect(pipe.transform(null)).toBe('—');
  });

  it('formats a UTC-suffixed timestamp', () => {
    const result = pipe.transform('2026-01-15T00:00:00Z');
    expect(result).not.toBe('—');
    expect(result.length).toBeGreaterThan(0);
  });

  it('treats an offset-less timestamp as UTC, not local time', () => {
    // Both representations of the same instant must format identically.
    const withZ = pipe.transform('2026-06-15T12:00:00Z');
    const withoutZ = pipe.transform('2026-06-15T12:00:00');

    expect(withoutZ).toBe(withZ);
  });
});
