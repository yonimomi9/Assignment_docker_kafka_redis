import { TestBed } from '@angular/core/testing';
import { Station } from '../station.model';
import { StationsTable } from './stations-table';

function station(id: number): Station {
  return {
    id,
    mac: `AA:BB:CC:DD:EE:0${id}`,
    ip: `10.0.0.${id}`,
    switchDetails: 'sw-1',
    operatingSystem: 'Windows',
    faculty: 'New Device',
    blockType: 'acl',
    status: 'Blocked',
    releasedUntil: null,
  };
}

describe('StationsTable', () => {
  function render(showReleaseTime = false) {
    const fixture = TestBed.createComponent(StationsTable);
    fixture.componentRef.setInput('stations', [station(1), station(2)]);
    fixture.componentRef.setInput('showReleaseTime', showReleaseTime);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('renders one row per station', () => {
    expect(render().querySelectorAll('tbody tr').length).toBe(2);
  });

  it('shows the Release time column only when asked', () => {
    expect(render(false).textContent).not.toContain('Release time');
    TestBed.resetTestingModule();
    expect(render(true).textContent).toContain('Release time');
  });

  it('select-all ticks every row, and a second click clears them', () => {
    const fixture = TestBed.createComponent(StationsTable);
    fixture.componentRef.setInput('stations', [station(1), station(2)]);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const all = el.querySelector<HTMLInputElement>('thead input')!;

    all.click();
    fixture.detectChanges();
    expect([...el.querySelectorAll<HTMLInputElement>('tbody input')].every((i) => i.checked)).toBe(true);

    all.click();
    fixture.detectChanges();
    expect([...el.querySelectorAll<HTMLInputElement>('tbody input')].some((i) => i.checked)).toBe(false);
  });

  describe('sortable headers', () => {
    function renderSorted(sortBy: string, sortDir: string) {
      const fixture = TestBed.createComponent(StationsTable);
      fixture.componentRef.setInput('stations', [station(1)]);
      fixture.componentRef.setInput('sortBy', sortBy);
      fixture.componentRef.setInput('sortDir', sortDir);
      fixture.detectChanges();
      return fixture;
    }

    it('has a real button in each of the six column headers', () => {
      const el = renderSorted('mac', 'asc').nativeElement as HTMLElement;
      const labels = [...el.querySelectorAll('thead th button.sort')].map((b) => b.textContent?.trim());
      expect(labels).toEqual(['Mac', 'IP', 'Switch details', 'Operating system', 'Faculty', 'Block type']);
    });

    it('marks only the sorted column: active, arrow and aria-sort', () => {
      const el = renderSorted('ip', 'desc').nativeElement as HTMLElement;
      const headers = [...el.querySelectorAll<HTMLElement>('thead th')].filter((th) => th.querySelector('button.sort'));

      const ip = headers[1];
      expect(ip.getAttribute('aria-sort')).toBe('descending');
      expect(ip.querySelector('button')!.classList).toContain('active');
      expect(ip.querySelector('.arrow')!.classList).toContain('desc');

      expect(headers[0].getAttribute('aria-sort')).toBe('none');
      expect(headers[0].querySelector('.arrow')).toBeNull();
      expect(el.querySelectorAll('.arrow').length).toBe(1);
    });

    it('shows an ascending arrow as ascending', () => {
      const el = renderSorted('mac', 'asc').nativeElement as HTMLElement;
      expect(el.querySelector('th[aria-sort=ascending] .arrow')).not.toBeNull();
      expect(el.querySelector('.arrow.desc')).toBeNull();
    });

    it('a click on a header emits that column', () => {
      const fixture = renderSorted('mac', 'asc');
      const emitted: string[] = [];
      fixture.componentInstance.sortChange.subscribe((c) => emitted.push(c));

      const buttons = fixture.nativeElement.querySelectorAll('thead th button.sort') as NodeListOf<HTMLButtonElement>;
      buttons[3].click();
      buttons[0].click();

      expect(emitted).toEqual(['operatingSystem', 'mac']);
    });
  });
});
