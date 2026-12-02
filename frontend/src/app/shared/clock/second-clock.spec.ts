import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { NOW_MS, SecondClock } from './second-clock';

describe('SecondClock', () => {
  let current: number;

  function create(): SecondClock {
    TestBed.configureTestingModule({ providers: [SecondClock, { provide: NOW_MS, useValue: () => current }] });
    return TestBed.inject(SecondClock);
  }

  /** Moves the fake time and the injected "now" forward together. */
  const tick = (ms: number) => {
    current += ms;
    vi.advanceTimersByTime(ms);
  };

  beforeEach(() => {
    vi.useFakeTimers();
    current = 1_000_000;
  });
  afterEach(() => vi.useRealTimers());

  it('does not run until it is started', () => {
    const clock = create();
    expect(vi.getTimerCount()).toBe(0);

    vi.advanceTimersByTime(10_000);
    expect(clock.now()).toBe(1_000_000);
  });

  it('starts with the time given by the injected source', () => {
    current = 5_000_000;
    expect(create().now()).toBe(5_000_000);
  });

  it('ticks once per second: nothing at 999 ms, a new value at 1000 ms', () => {
    const clock = create();
    clock.start();

    tick(999);
    expect(clock.now()).toBe(1_000_000);

    tick(1);
    expect(clock.now()).toBe(1_001_000);

    tick(1000);
    expect(clock.now()).toBe(1_002_000);
  });

  it('uses exactly one timer, even if start() is called again and again', () => {
    const clock = create();

    clock.start();
    clock.start();
    clock.start();

    expect(vi.getTimerCount()).toBe(1);
  });

  it('stop() clears the timer, and start() can run it again', () => {
    const clock = create();
    clock.start();

    clock.stop();
    expect(vi.getTimerCount()).toBe(0);
    tick(5000);
    expect(clock.now()).toBe(1_000_000); // frozen while stopped

    clock.start();
    expect(vi.getTimerCount()).toBe(1);
  });

  it('start() takes a fresh time at once, so the first value is not old', () => {
    const clock = create();
    current += 7000;

    clock.start();

    expect(clock.now()).toBe(1_007_000);
  });

  it('no timer is left when the owner is destroyed', () => {
    const clock = create();
    clock.start();
    expect(vi.getTimerCount()).toBe(1);

    TestBed.resetTestingModule(); // like destroying the table or the page

    expect(vi.getTimerCount()).toBe(0);
    tick(10_000);
    expect(clock.now()).toBe(1_000_000);
  });
});
