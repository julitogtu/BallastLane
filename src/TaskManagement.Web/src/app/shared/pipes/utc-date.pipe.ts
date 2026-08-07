import { formatDate } from '@angular/common';
import { LOCALE_ID, Pipe, PipeTransform, inject } from '@angular/core';
import { parseUtcDate } from '../../core/utc-date';

const ABSENT_VALUE_DISPLAY = '—';

@Pipe({ name: 'utcDate' })
export class UtcDatePipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(value: string | null, format = 'mediumDate'): string {
    if (!value) {
      return ABSENT_VALUE_DISPLAY;
    }
    return formatDate(parseUtcDate(value), format, this.locale);
  }
}
