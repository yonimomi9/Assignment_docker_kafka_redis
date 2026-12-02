import { CountdownPipe } from './countdown.pipe';

describe('CountdownPipe', () => {
  const pipe = new CountdownPipe();
  const now = new Date('2026-12-01T12:00:00Z').getTime();
  const at = (secondsFromNow: number) => new Date(now + secondsFromNow * 1000).toISOString();

  it('shows hours, minutes and seconds', () => {
    expect(pipe.transform(at(3661), now)).toBe('01:01:01');
    expect(pipe.transform(at(59), now)).toBe('00:00:59');
    expect(pipe.transform(at(60), now)).toBe('00:01:00');
  });

  it('shows 10 hours as 10:00:00 and 1 hour as 01:00:00', () => {
    expect(pipe.transform(at(10 * 3600), now)).toBe('10:00:00');
    expect(pipe.transform(at(3600), now)).toBe('01:00:00');
  });

  it('shows 00:00:00 exactly at the end', () => {
    expect(pipe.transform(at(0), now)).toBe('00:00:00');
  });

  it('never goes negative: after the end it stays at 00:00:00', () => {
    expect(pipe.transform(at(-1), now)).toBe('00:00:00');
    expect(pipe.transform(at(-86400), now)).toBe('00:00:00');
  });

  it('rounds up, so a part of a second left still counts as one second', () => {
    expect(pipe.transform(new Date(now + 200).toISOString(), now)).toBe('00:00:01');
    expect(pipe.transform(new Date(now + 1000).toISOString(), now)).toBe('00:00:01');
    expect(pipe.transform(new Date(now + 1001).toISOString(), now)).toBe('00:00:02');
  });

  it('counts down one second each time now moves one second', () => {
    const end = at(3600);
    expect(pipe.transform(end, now)).toBe('01:00:00');
    expect(pipe.transform(end, now + 1000)).toBe('00:59:59');
    expect(pipe.transform(end, now + 2000)).toBe('00:59:58');
  });

  it('handles more than 99 hours without breaking', () => {
    expect(pipe.transform(at(100 * 3600), now)).toBe('100:00:00');
  });

  it.each([['not a date'], [''], [null], [undefined]])('shows --:--:-- for the invalid value %j, without a crash', (value) => {
    expect(pipe.transform(value as string | null | undefined, now)).toBe('--:--:--');
  });

  it('shows --:--:-- when now is not a number', () => {
    expect(pipe.transform(at(60), Number.NaN)).toBe('--:--:--');
  });

  it('is pure: the same inputs always give the same text', () => {
    expect(pipe.transform(at(90), now)).toBe(pipe.transform(at(90), now));
  });
});
