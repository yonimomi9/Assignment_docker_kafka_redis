import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { COLUMNS_STORAGE_KEY } from './station-columns.store';
import { Station } from './station.model';
import { StationsPage } from './stations.page';
import { StationsService } from './stations.service';

function station(id: number): Station {
  return {
    id,
    mac: `mac-${id}`,
    ip: `10.0.0.${id}`,
    switchDetails: 'sw',
    operatingSystem: 'Windows',
    faculty: 'Policy-' + id,
    blockType: 'acl',
    status: 'Blocked',
    releasedUntil: null,
  };
}

describe('StationsPage: customize columns', () => {
  let calls: unknown[][];

  async function openPage(url = '/stations/blocked') {
    calls = [];
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'stations/blocked', component: StationsPage, data: { status: 'Blocked' } },
          { path: 'stations/released', component: StationsPage, data: { status: 'Released' } },
        ]),
        {
          provide: StationsService,
          useValue: {
            getStations: (...args: unknown[]) => {
              calls.push(args);
              return of([station(1), station(2)]);
            },
          },
        },
      ],
    });
    const harness = await RouterTestingHarness.create(url);
    harness.detectChanges();
    const el = harness.routeNativeElement as HTMLElement;
    return { harness, el };
  }

  const headers = (el: HTMLElement) => [...el.querySelectorAll('thead th button.sort')].map((b) => b.textContent?.trim());
  const open = (harness: RouterTestingHarness, el: HTMLElement) => {
    el.querySelector<HTMLButtonElement>('button.trigger')!.click();
    harness.detectChanges();
  };
  const box = (el: HTMLElement, label: string) =>
    [...el.querySelectorAll<HTMLLabelElement>('.panel .item')].find((l) => l.textContent?.trim() === label)!
      .querySelector('input')!;

  beforeEach(() => localStorage.clear());

  it('unchecking Faculty hides the column at once, sends no request, and saves the choice', async () => {
    const { harness, el } = await openPage();
    expect(headers(el)).toContain('Faculty');
    expect(calls.length).toBe(1); // the first load

    open(harness, el);
    box(el, 'Faculty').click();
    harness.detectChanges();

    expect(headers(el)).toEqual(['Mac', 'IP', 'Switch details', 'Operating system', 'Block type']);
    expect(el.textContent).not.toContain('Policy-1'); // the cells are gone too
    expect(calls.length).toBe(1); // a view setting only: no new request
    expect(JSON.parse(localStorage.getItem(COLUMNS_STORAGE_KEY)!)).toEqual([
      'mac',
      'ip',
      'switchDetails',
      'operatingSystem',
      'blockType',
    ]);
  });

  it('the column stays hidden after a page refresh, and on the other tab', async () => {
    const first = await openPage();
    open(first.harness, first.el);
    box(first.el, 'Faculty').click();
    first.harness.detectChanges();
    TestBed.resetTestingModule(); // like F5: everything in memory is gone, localStorage stays

    const afterF5 = await openPage();
    expect(headers(afterF5.el)).not.toContain('Faculty');
    TestBed.resetTestingModule();

    const otherTab = await openPage('/stations/released');
    expect(headers(otherTab.el)).not.toContain('Faculty');
  });

  it('hiding the sorted column goes back to Mac ascending with one new request', async () => {
    const { harness, el } = await openPage();
    [...el.querySelectorAll<HTMLButtonElement>('thead button.sort')].find((b) => b.textContent?.trim() === 'IP')!.click();
    harness.detectChanges();
    expect(calls.length).toBe(2);
    expect(calls[1]).toEqual(['Blocked', '', 'ip', 'asc']);

    open(harness, el);
    box(el, 'IP').click();
    harness.detectChanges();

    expect(headers(el)).not.toContain('IP');
    expect(calls.length).toBe(3);
    expect(calls[2]).toEqual(['Blocked', '', 'mac', 'asc']);
  });

  it('Reset brings all columns back', async () => {
    localStorage.setItem(COLUMNS_STORAGE_KEY, JSON.stringify(['ip']));
    const { harness, el } = await openPage();
    expect(headers(el)).toEqual(['IP']);

    open(harness, el);
    el.querySelector<HTMLButtonElement>('button.reset')!.click();
    harness.detectChanges();

    expect(headers(el).length).toBe(6);
  });

  it('with bad saved data the page shows all columns', async () => {
    localStorage.setItem(COLUMNS_STORAGE_KEY, '{oops');
    const { el } = await openPage();
    expect(headers(el).length).toBe(6);
  });
});

describe('StationsPage: release bar on both tabs', () => {
  const releasedStation = (id: number): Station => ({
    ...station(id),
    status: 'Released',
    releasedUntil: new Date(Date.now() + 3600_000).toISOString(),
  });

  async function openPage(url: string) {
    const getCalls: unknown[][] = [];
    const releaseCalls: unknown[][] = [];
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: 'stations/blocked', component: StationsPage, data: { status: 'Blocked' } },
          { path: 'stations/released', component: StationsPage, data: { status: 'Released' } },
        ]),
        {
          provide: StationsService,
          useValue: {
            getStations: (...args: unknown[]) => {
              getCalls.push(args);
              return of(args[0] === 'Released' ? [releasedStation(1), releasedStation(2)] : [station(1), station(2)]);
            },
            releaseStations: (...args: unknown[]) => {
              releaseCalls.push(args);
              return of({ releasedCount: 2, skippedIds: [] });
            },
          },
        },
      ],
    });
    const harness = await RouterTestingHarness.create(url);
    harness.detectChanges();
    return { harness, el: harness.routeNativeElement as HTMLElement, getCalls, releaseCalls };
  }

  afterEach(() => vi.restoreAllMocks());

  it('the release bar is shown on the Blocked and on the Released tab', async () => {
    for (const url of ['/stations/blocked', '/stations/released']) {
      const { el } = await openPage(url);
      expect(el.querySelector('app-release-bar'), url).not.toBeNull();
      expect(el.textContent).toContain('Release stations for');
      TestBed.resetTestingModule();
    }
  });

  it('on the Released tab: tick two rows, click 1 hour; sends the ids and hours, reloads, clears the ticks, stays on Released', async () => {
    const { harness, el, getCalls, releaseCalls } = await openPage('/stations/released');
    el.querySelector<HTMLInputElement>('thead input[type=checkbox]')!.click();
    harness.detectChanges();
    expect(el.querySelector('.count')?.textContent).toContain('2 selected');

    [...el.querySelectorAll<HTMLButtonElement>('button.release')].find((b) => b.textContent?.trim() === '1 hour')!.click();
    harness.detectChanges();

    expect(releaseCalls).toEqual([[[1, 2], 1]]);
    expect(getCalls.length).toBe(2);
    expect(getCalls[1][0]).toBe('Released');
    expect(el.querySelector('.count')?.textContent).toContain('0 selected');
    expect(el.querySelector('[role=status]')?.textContent).toContain('2 released');
    expect(el.querySelector('[role=status]')?.textContent).not.toContain('skipped');
    expect(el.querySelectorAll('tbody .pill').length).toBe(2); // still on the Released list
  });
});
