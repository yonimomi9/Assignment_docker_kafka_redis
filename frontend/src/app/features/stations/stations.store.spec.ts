import { TestBed } from '@angular/core/testing';
import { Subject, throwError } from 'rxjs';
import { Station } from './station.model';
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
  function create(getStations: StationsService['getStations']): StationsStore {
    TestBed.configureTestingModule({
      providers: [StationsStore, { provide: StationsService, useValue: { getStations } }],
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
});
