import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { COLUMNS_STORAGE_KEY, StationColumnsStore } from './station-columns.store';

const ALL = ['mac', 'ip', 'switchDetails', 'operatingSystem', 'faculty', 'blockType'];

describe('StationColumnsStore', () => {
  function create(): StationColumnsStore {
    TestBed.configureTestingModule({ providers: [StationColumnsStore] });
    return TestBed.inject(StationColumnsStore);
  }

  const keys = (store: StationColumnsStore) => store.columns().map((c) => c.key);
  const saved = () => localStorage.getItem(COLUMNS_STORAGE_KEY);

  beforeEach(() => localStorage.clear());
  afterEach(() => vi.restoreAllMocks());

  it('shows all six columns when nothing is saved', () => {
    expect(keys(create())).toEqual(ALL);
  });

  it('hides a column, and shows it again in its place', () => {
    const store = create();

    store.toggle('faculty');
    expect(keys(store)).toEqual(['mac', 'ip', 'switchDetails', 'operatingSystem', 'blockType']);
    expect(store.isVisible('faculty')).toBe(false);

    store.toggle('faculty');
    expect(keys(store)).toEqual(ALL); // back in table order, not at the end
  });

  it('the last shown column cannot be hidden', () => {
    const store = create();
    for (const key of ['mac', 'ip', 'switchDetails', 'operatingSystem', 'faculty']) {
      store.toggle(key as never);
    }
    expect(keys(store)).toEqual(['blockType']);

    store.toggle('blockType');

    expect(keys(store)).toEqual(['blockType']);
    expect(saved()).toBe('["blockType"]');
  });

  it('reset shows all columns again and saves that', () => {
    const store = create();
    store.toggle('ip');
    store.toggle('mac');

    store.reset();

    expect(keys(store)).toEqual(ALL);
    expect(JSON.parse(saved()!)).toEqual(ALL);
  });

  describe('saving', () => {
    it('saves the shown columns in table order under one key', () => {
      const store = create();
      store.toggle('faculty');
      store.toggle('mac');

      expect(COLUMNS_STORAGE_KEY).toBe('dashop.stations.columns');
      expect(JSON.parse(saved()!)).toEqual(['ip', 'switchDetails', 'operatingSystem', 'blockType']);
    });

    it('a new store (after F5, or on the other tab) reads the saved choice', () => {
      const first = create();
      first.toggle('faculty');
      TestBed.resetTestingModule();

      expect(keys(create())).toEqual(['mac', 'ip', 'switchDetails', 'operatingSystem', 'blockType']);
    });

    it.each([
      ['broken JSON', '{not json'],
      ['not an array', '"ip"'],
      ['an object', '{"ip":true}'],
      ['an empty array', '[]'],
      ['an unknown column', '["mac","status"]'],
      ['not strings', '[1,2]'],
      ['null', 'null'],
    ])('ignores saved data that is %s, and shows all columns', (_name, raw) => {
      localStorage.setItem(COLUMNS_STORAGE_KEY, raw);

      expect(keys(create())).toEqual(ALL);
    });

    it('still works when reading the storage throws', () => {
      vi.spyOn(Storage.prototype, 'getItem').mockImplementation(() => {
        throw new Error('blocked');
      });

      expect(keys(create())).toEqual(ALL);
    });

    it('still works when writing the storage throws (the choice lasts until reload)', () => {
      const store = create();
      vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
        throw new Error('quota');
      });

      store.toggle('ip');

      expect(store.isVisible('ip')).toBe(false);
    });
  });
});
