import { TestBed } from '@angular/core/testing';
import { Observable, Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { ReleaseHours, ReleaseResult, SortDirection, Station, StationSortBy } from './station.model';
import { StationsService } from './stations.service';
import { NOW_MS } from '../../shared/clock/second-clock';
import { StationsStore } from './stations.store';

const sample: Station = {
  id: 1,
  mac: 'AA:BB:CC:DD:EE:01',
  ip: '10.0.0.1',
  switchDetails: 'sw-1',
  operatingSystem: 'Windows',
  faculty: 'Policy',
  blockType: 'Manual',
  status: 'Blocked',
  releasedUntil: null,
};

describe('StationsStore', () => {
  function create(
    getStations: StationsService['getStations'],
    releaseStations: StationsService['releaseStations'] = () => new Subject<ReleaseResult>(),
  ): StationsStore {
    TestBed.configureTestingModule({
      providers: [StationsStore, { provide: StationsService, useValue: { getStations, releaseStations } }],
    });
    return TestBed.inject(StationsStore);
  }

  it('starts empty and not loading', () => {
    const store = create(() => new Subject<Station[]>());
    expect(store.stations()).toEqual([]);
    expect(store.loading()).toBe(false);
    expect(store.error()).toBeNull();
  });

  it('is loading until the answer arrives, then holds the list', () => {
    const answer = new Subject<Station[]>();
    const store = create(() => answer);

    store.load('Blocked');
    expect(store.loading()).toBe(true);

    answer.next([sample]);
    expect(store.loading()).toBe(false);
    expect(store.stations()).toEqual([sample]);
    expect(store.error()).toBeNull();
  });

  it('asks the service for the given status', () => {
    const calls: string[] = [];
    const store = create((status) => {
      calls.push(status ?? 'all');
      return new Subject<Station[]>();
    });

    store.load('Released');
    expect(calls).toEqual(['Released']);
  });

  it('sets an error and an empty list when the call fails', () => {
    const store = create(() => throwError(() => new Error('boom')));

    store.load('Blocked');

    expect(store.loading()).toBe(false);
    expect(store.error()).toBe('Could not load stations.');
    expect(store.stations()).toEqual([]);
  });

  it('passes the search text to the service', () => {
    const calls: (string | undefined)[] = [];
    const store = create((_status, search) => {
      calls.push(search);
      return new Subject<Station[]>();
    });

    store.load('Blocked', 'acl');
    expect(calls).toEqual(['acl']);
  });

  it('a newer request cancels the older one, so a slow old answer cannot overwrite the new result', () => {
    const first = new Subject<Station[]>();
    const second = new Subject<Station[]>();
    const answers = [first, second];
    const store = create(() => answers.shift()!);
    const other = { ...sample, id: 2 };

    store.load('Blocked', 'a');
    store.load('Blocked', 'ab');

    second.next([other]);
    first.next([sample]); // the old request answers late
    expect(first.observed).toBe(false); // it was cancelled
    expect(store.stations()).toEqual([other]);
    expect(store.loading()).toBe(false);
  });

  describe('sorting', () => {
    type Call = { status?: string; search?: string; sortBy?: StationSortBy; sortDir?: SortDirection };

    function createRecording() {
      const calls: Call[] = [];
      const answers: Subject<Station[]>[] = [];
      const store = create((status, search, sortBy, sortDir) => {
        calls.push({ status, search, sortBy, sortDir });
        const answer = new Subject<Station[]>();
        answers.push(answer);
        return answer;
      });
      return { store, calls, answers };
    }

    it('starts with mac ascending, and the first load sends it', () => {
      const { store, calls } = createRecording();

      expect(store.sortBy()).toBe('mac');
      expect(store.sortDir()).toBe('asc');

      store.load('Blocked');
      expect(calls).toEqual([{ status: 'Blocked', search: '', sortBy: 'mac', sortDir: 'asc' }]);
    });

    it('a new column sorts ascending and loads again with the same status and search', () => {
      const { store, calls } = createRecording();
      store.load('Released', 'acl');

      store.sort('ip');

      expect(store.sortBy()).toBe('ip');
      expect(store.sortDir()).toBe('asc');
      expect(calls[1]).toEqual({ status: 'Released', search: 'acl', sortBy: 'ip', sortDir: 'asc' });
    });

    it('the same column again flips the direction each time', () => {
      const { store, calls } = createRecording();
      store.load('Blocked');

      store.sort('mac');
      expect(store.sortDir()).toBe('desc');
      expect(calls[1].sortDir).toBe('desc');

      store.sort('mac');
      expect(store.sortDir()).toBe('asc');
      expect(calls[2].sortDir).toBe('asc');
    });

    it('a sort change cancels the request that is still running', () => {
      const { store, answers } = createRecording();
      const other = { ...sample, id: 2 };
      store.load('Blocked');
      store.sort('ip');

      answers[1].next([other]);
      answers[0].next([sample]); // slow old answer
      expect(answers[0].observed).toBe(false);
      expect(store.stations()).toEqual([other]);
    });

    it('a later search keeps the chosen sort', () => {
      const { store, calls } = createRecording();
      store.load('Blocked');
      store.sort('faculty');

      store.load('Blocked', 'abc');

      expect(calls[2]).toEqual({ status: 'Blocked', search: 'abc', sortBy: 'faculty', sortDir: 'asc' });
    });
  });

  describe('selection and release', () => {
    const rows = [1, 2, 3].map((id) => ({ ...sample, id }));

    /** A store whose list calls answer at once with the given rows, and that records every call. */
    function createLoaded(options: { release?: () => Subject<ReleaseResult> | ReturnType<typeof throwError> } = {}) {
      const listCalls: unknown[][] = [];
      const releaseCalls: { ids: number[]; hours: ReleaseHours }[] = [];
      const lists = [rows];
      const releaseAnswer = new Subject<ReleaseResult>();
      const store = create(
        (...args) => {
          listCalls.push(args);
          const answer = new Subject<Station[]>();
          queueMicrotask(() => answer.next(lists[0]));
          return answer;
        },
        (ids, hours) => {
          releaseCalls.push({ ids, hours });
          return (options.release?.() ?? releaseAnswer) as Subject<ReleaseResult>;
        },
      );
      return { store, listCalls, releaseCalls, releaseAnswer, lists };
    }

    async function loaded(options: Parameters<typeof createLoaded>[0] = {}) {
      const ctx = createLoaded(options);
      ctx.store.load('Blocked');
      await Promise.resolve();
      return ctx;
    }

    it('toggle ticks and unticks one row', async () => {
      const { store } = await loaded();

      store.toggle(2);
      expect([...store.selectedIds()]).toEqual([2]);
      expect(store.selectedCount()).toBe(1);

      store.toggle(2);
      expect(store.selectedCount()).toBe(0);
    });

    it('toggleAll ticks every loaded row, and a second call clears them', async () => {
      const { store } = await loaded();

      store.toggleAll();
      expect([...store.selectedIds()].sort()).toEqual([1, 2, 3]);

      store.toggleAll();
      expect(store.selectedCount()).toBe(0);
    });

    it('toggleAll ticks the rest when only some rows are ticked', async () => {
      const { store } = await loaded();
      store.toggle(1);

      store.toggleAll();

      expect(store.selectedCount()).toBe(3);
    });

    it('clearSelection unticks everything', async () => {
      const { store } = await loaded();
      store.toggleAll();

      store.clearSelection();

      expect(store.selectedCount()).toBe(0);
    });

    it('a new load (search, sort or tab) clears the selection', async () => {
      const { store } = await loaded();
      store.toggleAll();

      store.load('Blocked', 'abc');
      expect(store.selectedCount()).toBe(0);

      store.toggle(1);
      store.sort('ip');
      expect(store.selectedCount()).toBe(0);
    });

    it('rows ticked while the list is loading stay only if they are still shown', async () => {
      const answer = new Subject<Station[]>();
      const store = create(() => answer);
      store.load('Blocked');
      store.toggle(1);
      store.toggle(99);

      answer.next([sample]); // only station 1 is in the new list

      expect([...store.selectedIds()]).toEqual([1]);
    });

    it('release does nothing when nothing is selected', async () => {
      const { store, releaseCalls } = await loaded();

      store.release(1);

      expect(releaseCalls).toEqual([]);
      expect(store.releasing()).toBe(false);
    });

    it('release sends the selected ids and the hours, and is busy until the answer', async () => {
      const { store, releaseCalls } = await loaded();
      store.toggle(1);
      store.toggle(3);

      store.release(10);

      expect(releaseCalls).toEqual([{ ids: [1, 3], hours: 10 }]);
      expect(store.releasing()).toBe(true);
    });

    it('a second click while releasing is ignored', async () => {
      const { store, releaseCalls } = await loaded();
      store.toggle(1);

      store.release(1);
      store.release(1);

      expect(releaseCalls.length).toBe(1);
    });

    it('after a release the list is loaded again, the selection is cleared and the result is shown', async () => {
      const { store, listCalls, releaseAnswer, lists } = await loaded();
      store.toggle(1);
      store.toggle(2);
      expect(listCalls.length).toBe(1);
      lists[0] = [rows[2]]; // stations 1 and 2 are gone from the Blocked list now

      store.release(1);
      releaseAnswer.next({ releasedCount: 2, skippedIds: [] });
      await Promise.resolve();

      expect(store.releasing()).toBe(false);
      expect(listCalls.length).toBe(2); // reloaded
      expect(listCalls[1][0]).toBe('Blocked');
      expect(store.selectedCount()).toBe(0);
      expect(store.stations().map((s) => s.id)).toEqual([3]);
      expect(store.releaseMessage()).toBe('2 released');
    });

    it('the message says how many were skipped', async () => {
      const { store, releaseAnswer } = await loaded();
      store.toggle(1);

      store.release(1);
      releaseAnswer.next({ releasedCount: 2, skippedIds: [5] });

      expect(store.releaseMessage()).toBe('2 released, 1 skipped');
    });

    it('the message goes away after a few seconds', async () => {
      vi.useFakeTimers();
      try {
        const { store, releaseAnswer } = await loaded();
        store.toggle(1);
        store.release(1);
        releaseAnswer.next({ releasedCount: 1, skippedIds: [] });
        expect(store.releaseMessage()).toBe('1 released');

        vi.advanceTimersByTime(4000);

        expect(store.releaseMessage()).toBeNull();
      } finally {
        vi.useRealTimers();
      }
    });

    it('on an error the selection stays, an error is shown and the list is not reloaded', async () => {
      const { store, listCalls } = await loaded({ release: () => throwError(() => new Error('boom')) });
      store.toggle(1);
      store.toggle(2);

      store.release(10);

      expect(store.releasing()).toBe(false);
      expect(store.releaseError()).toBe('Could not release the stations. Please try again.');
      expect([...store.selectedIds()].sort()).toEqual([1, 2]);
      expect(listCalls.length).toBe(1);
      expect(store.releaseMessage()).toBeNull();
    });

    it('trying again after an error clears the old error', async () => {
      let fail = true;
      const answer = new Subject<ReleaseResult>();
      const { store } = await loaded({ release: () => (fail ? throwError(() => new Error('boom')) : answer) });
      store.toggle(1);
      store.release(1);
      expect(store.releaseError()).not.toBeNull();

      fail = false;
      store.release(1);

      expect(store.releaseError()).toBeNull();
      expect(store.releasing()).toBe(true);
    });
  });

  describe('refresh and auto refresh (fake timers)', () => {
    beforeEach(() => vi.useFakeTimers());
    afterEach(() => vi.useRealTimers());

    const other = { ...sample, id: 2 };

    /** A store whose list calls are recorded. By default each call answers at once with one station. */
    function setup(answer: () => Observable<Station[]> = () => of([sample])) {
      const calls: unknown[][] = [];
      const store = create((...args) => {
        calls.push(args);
        return answer();
      });
      return { store, calls };
    }

    /** A store where every list call stays open until the test answers it. */
    function setupManual() {
      const answers: Subject<Station[]>[] = [];
      const ctx = setup(() => {
        const answer = new Subject<Station[]>();
        answers.push(answer);
        return answer;
      });
      return { ...ctx, answers };
    }

    it('is every 10 seconds by default', () => {
      expect(setup().store.refreshSeconds()).toBe(10);
    });

    it('does not run before the first load', () => {
      const { calls } = setup();
      vi.advanceTimersByTime(60000);
      expect(calls.length).toBe(0);
    });

    it('refreshes every 10 seconds after the first load', () => {
      const { store, calls } = setup();
      store.load('Blocked');
      expect(calls.length).toBe(1);

      vi.advanceTimersByTime(9999);
      expect(calls.length).toBe(1);
      vi.advanceTimersByTime(1);
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(10000);
      expect(calls.length).toBe(3);
    });

    it('a refresh asks for the same status, search and sort', () => {
      const { store, calls } = setup();
      store.load('Released', 'abc');
      store.sort('ip');

      vi.advanceTimersByTime(10000);

      expect(calls[calls.length - 1]).toEqual(['Released', 'abc', 'ip', 'asc']);
    });

    it('a tick is skipped while a request is still running (no overlapping requests)', () => {
      const { store, calls, answers } = setupManual();
      store.load('Blocked'); // stays open

      vi.advanceTimersByTime(30000); // three ticks
      expect(calls.length).toBe(1);

      answers[0].next([sample]);
      vi.advanceTimersByTime(10000); // the next tick (t = 40 s)
      expect(calls.length).toBe(2);
    });

    it('the Refresh button does nothing while a request is running', () => {
      const { store, calls } = setupManual();
      store.load('Blocked');

      store.refresh();

      expect(calls.length).toBe(1);
    });

    it('a manual refresh loads now and the period starts again from zero', () => {
      const { store, calls } = setup();
      store.load('Blocked');

      vi.advanceTimersByTime(8000);
      store.refresh();
      expect(calls.length).toBe(2); // now, not at 10 s

      vi.advanceTimersByTime(9999); // 18 s after the start, only 9.999 s after the manual refresh
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(1);
      expect(calls.length).toBe(3);
    });

    it('Off stops the timer, and a new period starts from zero when it is turned on again', () => {
      const { store, calls } = setup();
      store.load('Blocked');

      store.setRefreshSeconds(0);
      vi.advanceTimersByTime(120000);
      expect(calls.length).toBe(1);

      store.setRefreshSeconds(30);
      vi.advanceTimersByTime(29999);
      expect(calls.length).toBe(1);
      vi.advanceTimersByTime(1);
      expect(calls.length).toBe(2);
    });

    it('changing the period restarts it from zero', () => {
      const { store, calls } = setup();
      store.load('Blocked');
      vi.advanceTimersByTime(9000);

      store.setRefreshSeconds(60);
      vi.advanceTimersByTime(59999);
      expect(calls.length).toBe(1);
      vi.advanceTimersByTime(1);
      expect(calls.length).toBe(2);
    });

    it('a search or a sort also starts the period again', () => {
      const { store, calls } = setup();
      store.load('Blocked');
      vi.advanceTimersByTime(9000);

      store.load('Blocked', 'abc');
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(9999);
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(1);
      expect(calls.length).toBe(3);
    });

    it('no timer is left running after the page is destroyed', () => {
      const { store, calls } = setup();
      store.load('Blocked');
      expect(calls.length).toBe(1);

      TestBed.resetTestingModule(); // destroys the injector, like leaving the page does
      vi.advanceTimersByTime(300000);

      expect(calls.length).toBe(1);
      expect(vi.getTimerCount()).toBe(0);
    });

    it('a refresh is silent: the old rows stay, the first-load state does not come back', () => {
      const { store, answers } = setupManual();
      store.load('Blocked');
      answers[0].next([sample]);
      expect(store.loaded()).toBe(true);

      vi.advanceTimersByTime(10000); // the refresh is running
      expect(store.loading()).toBe(true); // only the button's spinner uses this
      expect(store.loaded()).toBe(true);
      expect(store.stations()).toEqual([sample]); // still on screen
      expect(store.error()).toBeNull();

      answers[1].next([other]);
      expect(store.stations()).toEqual([other]);
      expect(store.loading()).toBe(false);
    });

    it('a failed refresh keeps the old rows, shows a small message and tries again at the next tick', () => {
      const { store, answers } = setupManual();
      store.load('Blocked');
      answers[0].next([sample]);

      vi.advanceTimersByTime(10000);
      answers[1].error(new Error('server down'));

      expect(store.stations()).toEqual([sample]); // kept
      expect(store.error()).toBeNull(); // not the blocking error
      expect(store.refreshError()).toBe('Could not refresh the list. Trying again soon.');
      expect(store.loading()).toBe(false);

      vi.advanceTimersByTime(10000); // the next tick tries again
      expect(answers.length).toBe(3);
      answers[2].next([other]);

      expect(store.refreshError()).toBeNull();
      expect(store.stations()).toEqual([other]);
    });

    it('the failed-refresh message does not promise a retry when auto refresh is off', () => {
      const { store, answers } = setupManual();
      store.load('Blocked');
      answers[0].next([sample]);
      store.setRefreshSeconds(0);

      store.refresh();
      answers[1].error(new Error('server down'));

      expect(store.refreshError()).toBe('Could not refresh the list.');
    });

    it('a failed first load is still the blocking error, and a later refresh can recover', () => {
      const { store, answers } = setupManual();
      store.load('Blocked');
      answers[0].error(new Error('boom'));
      expect(store.error()).toBe('Could not load stations.');
      expect(store.loaded()).toBe(true);

      vi.advanceTimersByTime(10000);
      answers[1].next([sample]);

      expect(store.error()).toBeNull();
      expect(store.stations()).toEqual([sample]);
    });

    describe('selection while refreshing', () => {
      const three = [1, 2, 3].map((id) => ({ ...sample, id }));

      it('a refresh keeps ticked rows that still exist and drops the ones that are gone', () => {
        const { store, answers } = setupManual();
        store.load('Blocked');
        answers[0].next(three);
        store.toggle(1);
        store.toggle(2);

        store.refresh();
        answers[1].next([three[1], three[2]]); // station 1 is gone

        expect([...store.selectedIds()]).toEqual([2]);
      });

      it('the selection stays ticked while the refresh is running', () => {
        const { store, answers } = setupManual();
        store.load('Blocked');
        answers[0].next(three);
        store.toggle(3);

        vi.advanceTimersByTime(10000);

        expect([...store.selectedIds()]).toEqual([3]);
        answers[1].next(three);
        expect([...store.selectedIds()]).toEqual([3]);
      });

      it('a failed refresh keeps the selection', () => {
        const { store, answers } = setupManual();
        store.load('Blocked');
        answers[0].next(three);
        store.toggle(1);

        store.refresh();
        answers[1].error(new Error('boom'));

        expect([...store.selectedIds()]).toEqual([1]);
      });

      it('a search, a sort or a tab change (a new load) clears the selection', () => {
        const { store, answers } = setupManual();
        store.load('Blocked');
        answers[0].next(three);
        store.toggle(1);
        store.load('Blocked', 'abc');
        expect(store.selectedCount()).toBe(0);

        answers[1].next(three);
        store.toggle(1);
        store.sort('faculty');
        expect(store.selectedCount()).toBe(0);
      });
    });
  });

  describe('hiding the sorted column', () => {
    type Call = { sortBy?: StationSortBy; sortDir?: SortDirection };

    function setup() {
      const calls: Call[] = [];
      const store = create((_status, _search, sortBy, sortDir) => {
        calls.push({ sortBy, sortDir });
        return new Subject<Station[]>();
      });
      store.load('Blocked');
      return { store, calls };
    }
    const without = (...hidden: StationSortBy[]) =>
      new Set<StationSortBy>(['mac', 'ip', 'switchDetails', 'operatingSystem', 'faculty', 'blockType'].filter((k) => !hidden.includes(k as StationSortBy)) as StationSortBy[]);

    it('goes back to Mac ascending and loads again when the sorted column is hidden', () => {
      const { store, calls } = setup();
      store.sort('ip');
      store.sort('ip'); // IP descending
      expect(calls.length).toBe(3);

      store.resetSortIfHidden(without('ip'));

      expect(store.sortBy()).toBe('mac');
      expect(store.sortDir()).toBe('asc');
      expect(calls.length).toBe(4);
      expect(calls[3]).toEqual({ sortBy: 'mac', sortDir: 'asc' });
    });

    it('does nothing when the sorted column is still shown', () => {
      const { store, calls } = setup();
      store.sort('ip');

      store.resetSortIfHidden(without('faculty'));

      expect(store.sortBy()).toBe('ip');
      expect(calls.length).toBe(2); // no extra request
    });

    it('does nothing when the sort is already the default, even if Mac is hidden', () => {
      const { store, calls } = setup();

      store.resetSortIfHidden(without('mac'));

      expect(store.sortBy()).toBe('mac');
      expect(store.sortDir()).toBe('asc');
      expect(calls.length).toBe(1);
    });

    it('Mac descending with Mac hidden goes back to Mac ascending', () => {
      const { store, calls } = setup();
      store.sort('mac'); // Mac descending

      store.resetSortIfHidden(without('mac'));

      expect(store.sortDir()).toBe('asc');
      expect(calls[calls.length - 1]).toEqual({ sortBy: 'mac', sortDir: 'asc' });
    });

    it('clears the selection like any other sort change', () => {
      const answer = new Subject<Station[]>();
      const store = create(() => answer);
      store.load('Blocked');
      answer.next([sample]);
      store.sort('ip');
      answer.next([sample]);
      store.toggle(1);

      store.resetSortIfHidden(without('ip'));

      expect(store.selectedCount()).toBe(0);
    });
  });

  describe('refresh when a release ends (fake timers)', () => {
    const T0 = Date.parse('2026-12-02T12:00:00Z');
    const at = (seconds: number) => new Date(T0 + seconds * 1000).toISOString();
    const rel = (id: number, seconds: number | null): Station => ({
      ...sample,
      id,
      status: 'Released',
      releasedUntil: seconds === null ? null : at(seconds),
    });

    beforeEach(() => {
      vi.useFakeTimers();
      vi.setSystemTime(T0);
    });
    afterEach(() => vi.useRealTimers());

    /** Auto refresh is Off, so only the end-time timer can cause a second call. Each call takes the next answer. */
    function setup(...answers: (Station[] | 'error')[]) {
      let n = 0;
      const calls: unknown[][] = [];
      TestBed.configureTestingModule({
        providers: [
          StationsStore,
          { provide: NOW_MS, useValue: () => Date.now() },
          {
            provide: StationsService,
            useValue: {
              getStations: (...args: unknown[]) => {
                calls.push(args);
                const a = answers[Math.min(n++, answers.length - 1)];
                return a === 'error' ? throwError(() => new Error('boom')) : of(a);
              },
              releaseStations: () => new Subject<ReleaseResult>(),
            },
          },
        ],
      });
      const store = TestBed.inject(StationsStore);
      store.setRefreshSeconds(0);
      return { store, calls };
    }

    it('waits for the earliest end time plus the margin, then refreshes once', () => {
      const { store, calls } = setup([rel(1, 60), rel(2, 30), rel(3, 90)], []);
      store.load('Released');
      expect(calls.length).toBe(1);

      vi.advanceTimersByTime(30999);
      expect(calls.length).toBe(1);
      vi.advanceTimersByTime(1);
      expect(calls.length).toBe(2);
    });

    it('stations that end together cause one refresh', () => {
      const { store, calls } = setup([rel(1, 30), rel(2, 30), rel(3, 30)], []);
      store.load('Released');
      vi.advanceTimersByTime(60000);
      expect(calls.length).toBe(2);
    });

    it('the refresh is silent and the expired rows disappear', () => {
      const { store } = setup([rel(1, 30), rel(2, 600)], [rel(2, 600)]);
      store.load('Released');
      vi.advanceTimersByTime(31000);
      expect(store.stations().map((s) => s.id)).toEqual([2]);
      expect(store.error()).toBeNull();
    });

    it('plans again after every load, for the next earliest end time', () => {
      const { store, calls } = setup([rel(1, 30), rel(2, 100)], [rel(2, 100)], []);
      store.load('Released');
      vi.advanceTimersByTime(31000);
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(69000); // now 100 s + 0 margin
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(1000);
      expect(calls.length).toBe(3);
    });

    it('a new load (search or sort) moves the plan to the new earliest end time', () => {
      const { store, calls } = setup([rel(1, 30)], [rel(2, 500)], []);
      store.load('Released');
      store.load('Released', 'x'); // answer has only a late end time
      vi.advanceTimersByTime(60000);
      expect(calls.length).toBe(2); // the old 30 s plan is gone
    });

    it('does not schedule on the Blocked tab', () => {
      const { store, calls } = setup([{ ...sample, releasedUntil: at(30) }], []);
      store.load('Blocked');
      expect(vi.getTimerCount()).toBe(0);
      vi.advanceTimersByTime(60000);
      expect(calls.length).toBe(1);
      expect(store).toBeTruthy();
    });

    it('does not schedule when no station has a valid end time', () => {
      const { store } = setup([rel(1, null), { ...rel(2, 1), releasedUntil: 'nonsense' }]);
      store.load('Released');
      expect(vi.getTimerCount()).toBe(0);
    });

    it('no loop: if the server still returns the same station, it does not ask again', () => {
      const same = [rel(1, 30)];
      const { store, calls } = setup(same);
      store.load('Released');
      vi.advanceTimersByTime(600000);
      expect(calls.length).toBe(2); // one extra refresh only
      expect(store.stations().length).toBe(1);
    });

    it('an end time that is already past is left to the normal auto refresh', () => {
      const { store, calls } = setup([rel(1, -30)]);
      store.load('Released');
      expect(vi.getTimerCount()).toBe(0);
      vi.advanceTimersByTime(600000);
      expect(calls.length).toBe(1);
      expect(store).toBeTruthy();
    });

    it('a renewed station (a new end time) is planned again', () => {
      const { store, calls } = setup([rel(1, 30)], [rel(1, 200)], []);
      store.load('Released');
      vi.advanceTimersByTime(31000);
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(170000);
      expect(calls.length).toBe(3);
    });

    it('a very long wait is clamped, fires early and plans again', () => {
      const far = 40 * 24 * 3600; // 40 days
      const { store, calls } = setup([rel(1, far)], [rel(1, far)], []);
      store.load('Released');
      vi.advanceTimersByTime(2_147_483_647);
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(far * 1000 - 2_147_483_647 + 1000);
      expect(calls.length).toBe(3);
    });

    it('a failed refresh keeps the rows and the plan', () => {
      const { store, calls } = setup([rel(1, 30), rel(2, 90)], 'error', []);
      store.load('Released');
      vi.advanceTimersByTime(31000);
      expect(calls.length).toBe(2);
      expect(store.stations().length).toBe(2);
      expect(store.refreshError()).not.toBeNull();
      vi.advanceTimersByTime(60000); // end of station 2 at 90 s + margin
      expect(calls.length).toBe(3);
    });

    it('while a request runs there is no timer; its answer plans again', () => {
      const answers: Subject<Station[]>[] = [];
      TestBed.configureTestingModule({
        providers: [
          StationsStore,
          { provide: NOW_MS, useValue: () => Date.now() },
          {
            provide: StationsService,
            useValue: {
              getStations: () => {
                const s = new Subject<Station[]>();
                answers.push(s);
                return s;
              },
              releaseStations: () => new Subject<ReleaseResult>(),
            },
          },
        ],
      });
      const store = TestBed.inject(StationsStore);
      store.setRefreshSeconds(0);
      store.load('Released');
      answers[0].next([rel(1, 30), rel(2, 120)]);
      store.refresh(); // a request is running
      expect(vi.getTimerCount()).toBe(0);
      vi.advanceTimersByTime(31000);
      expect(answers.length).toBe(2); // nothing extra was asked
      answers[1].next([rel(2, 120)]);
      vi.advanceTimersByTime(90000);
      expect(answers.length).toBe(3);
    });

    it('clears the timer when the tab changes', () => {
      const { store, calls } = setup([rel(1, 30)], [sample]);
      store.load('Released');
      store.load('Blocked');
      vi.advanceTimersByTime(60000);
      expect(calls.length).toBe(2);
      expect(vi.getTimerCount()).toBe(0);
    });

    it('a release (renew) on the Released tab moves the planned refresh to the new end time', () => {
      let list = [rel(1, 30)];
      const calls: unknown[][] = [];
      TestBed.configureTestingModule({
        providers: [
          StationsStore,
          { provide: NOW_MS, useValue: () => Date.now() },
          {
            provide: StationsService,
            useValue: {
              getStations: (...args: unknown[]) => {
                calls.push(args);
                return of(list);
              },
              releaseStations: () => of({ releasedCount: 1, skippedIds: [] }),
            },
          },
        ],
      });
      const store = TestBed.inject(StationsStore);
      store.setRefreshSeconds(0);
      store.load('Released');
      store.toggle(1);

      list = [rel(1, 3600)]; // the server renewed the station to 1 hour from now
      store.release(1); // sends the release, then reloads
      expect(calls.length).toBe(2);
      expect(store.selectedCount()).toBe(0);

      vi.advanceTimersByTime(60000); // the old 30 s plan is gone: no refresh at 31 s
      expect(calls.length).toBe(2);
      vi.advanceTimersByTime(3541000); // 3600 s + margin
      expect(calls.length).toBe(3);
    });

    it('no timer is left after the page is destroyed', () => {
      const { store, calls } = setup([rel(1, 30)], []);
      store.load('Released');
      expect(vi.getTimerCount()).toBeGreaterThan(0);
      TestBed.resetTestingModule();
      vi.advanceTimersByTime(600000);
      expect(calls.length).toBe(1);
      expect(vi.getTimerCount()).toBe(0);
    });
  });
});
