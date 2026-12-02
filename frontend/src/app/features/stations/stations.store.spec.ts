import { TestBed } from '@angular/core/testing';
import { Subject, throwError } from 'rxjs';
import { vi } from 'vitest';
import { ReleaseHours, ReleaseResult, SortDirection, Station, StationSortBy } from './station.model';
import { StationsService } from './stations.service';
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
});
