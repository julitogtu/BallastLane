import { StatusLabelPipe } from './status-label.pipe';

describe('StatusLabelPipe', () => {
  const pipe = new StatusLabelPipe();

  it('renders readable labels for each supported status', () => {
    expect(pipe.transform('pending')).toBe('Pending');
    expect(pipe.transform('inProgress')).toBe('In Progress');
    expect(pipe.transform('completed')).toBe('Completed');
  });
});
