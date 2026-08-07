// The backend always stores/returns UTC timestamps, but System.Text.Json only appends a "Z"
// suffix when DateTime.Kind is Utc; values round-tripped through SQLite come back as
// Kind=Unspecified and serialize WITHOUT an offset. The JS Date constructor treats an
// offset-less ISO string as local time, which would silently misinterpret these values.
// Every backend timestamp must be parsed through this function, never `new Date(value)` directly.
const HAS_EXPLICIT_OFFSET = /(?:Z|[+-]\d{2}:\d{2})$/;

export function parseUtcDate(value: string): Date {
  const normalized = HAS_EXPLICIT_OFFSET.test(value) ? value : `${value}Z`;
  return new Date(normalized);
}
