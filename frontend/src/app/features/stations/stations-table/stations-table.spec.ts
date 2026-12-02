import { TestBed } from '@angular/core/testing';
import { STATION_COLUMNS, Station } from '../station.model';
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

  describe('selection (state comes from the page, clicks go back as events)', () => {
    function renderWith(selected: number[]) {
      const fixture = TestBed.createComponent(StationsTable);
      fixture.componentRef.setInput('stations', [station(1), station(2)]);
      fixture.componentRef.setInput('selectedIds', new Set(selected));
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      return {
        fixture,
        header: el.querySelector<HTMLInputElement>('thead input')!,
        rows: [...el.querySelectorAll<HTMLInputElement>('tbody input')],
      };
    }

    it('nothing ticked: no box is checked and the header is not indeterminate', () => {
      const { header, rows } = renderWith([]);
      expect(rows.some((r) => r.checked)).toBe(false);
      expect(header.checked).toBe(false);
      expect(header.indeterminate).toBe(false);
    });

    it('some ticked: only those rows are checked and the header is indeterminate', () => {
      const { header, rows } = renderWith([2]);
      expect(rows.map((r) => r.checked)).toEqual([false, true]);
      expect(header.checked).toBe(false);
      expect(header.indeterminate).toBe(true);
    });

    it('all ticked: the header is checked, not indeterminate', () => {
      const { header, rows } = renderWith([1, 2]);
      expect(rows.every((r) => r.checked)).toBe(true);
      expect(header.checked).toBe(true);
      expect(header.indeterminate).toBe(false);
    });

    it('ids that are not shown do not count for the header', () => {
      const { header } = renderWith([99]);
      expect(header.checked).toBe(false);
      expect(header.indeterminate).toBe(false);
    });

    it('a row checkbox emits its station id', () => {
      const { fixture, rows } = renderWith([]);
      const emitted: number[] = [];
      fixture.componentInstance.rowToggled.subscribe((id) => emitted.push(id));

      rows[1].click();

      expect(emitted).toEqual([2]);
    });

    it('the header checkbox emits allToggled', () => {
      const { fixture, header } = renderWith([]);
      let count = 0;
      fixture.componentInstance.allToggled.subscribe(() => count++);

      header.click();

      expect(count).toBe(1);
    });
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

  describe('shown columns', () => {
    function renderColumns(keys: string[], showReleaseTime = false, stations: Station[] = [station(1)]) {
      const fixture = TestBed.createComponent(StationsTable);
      fixture.componentRef.setInput('stations', stations);
      fixture.componentRef.setInput('columns', STATION_COLUMNS.filter((c) => keys.includes(c.key)));
      fixture.componentRef.setInput('showReleaseTime', showReleaseTime);
      fixture.detectChanges();
      return fixture.nativeElement as HTMLElement;
    }

    it('shows all six columns by default', () => {
      const el = render();
      expect(el.querySelectorAll('thead th button.sort').length).toBe(6);
      expect(el.querySelectorAll('tbody tr:first-child td').length).toBe(9); // check, chevron, 6, ...
    });

    it('a hidden column disappears from the header and from every cell', () => {
      const el = renderColumns(['mac', 'ip', 'switchDetails', 'operatingSystem', 'blockType'], false, [station(1), station(2)]);

      const labels = [...el.querySelectorAll('thead th button.sort')].map((b) => b.textContent?.trim());
      expect(labels).toEqual(['Mac', 'IP', 'Switch details', 'Operating system', 'Block type']);
      expect(el.textContent).not.toContain('New Device'); // the Faculty cells
      expect(el.querySelectorAll('tbody tr:first-child td').length).toBe(8);
    });

    it('cells match the header order', () => {
      const el = renderColumns(['blockType', 'mac']);
      const cells = [...el.querySelectorAll('tbody tr td')].map((td) => td.textContent?.trim());
      expect(cells.filter(Boolean)).toEqual(['AA:BB:CC:DD:EE:01', 'acl', '…']); // mac before block type (table order)
    });

    it('the row checkbox, the chevron and the ... button always stay', () => {
      const el = renderColumns(['ip']);
      expect(el.querySelector('thead input')).not.toBeNull();
      expect(el.querySelector('tbody td.check input')).not.toBeNull();
      expect(el.querySelector('tbody button.chev')).not.toBeNull();
      expect(el.querySelector('tbody button.dots')).not.toBeNull();
    });

    it('the Release time column is not part of the setting and stays', () => {
      const el = renderColumns(['ip'], true);
      expect(el.textContent).toContain('Release time');
      expect(el.querySelectorAll('tbody tr:first-child td').length).toBe(2 + 1 + 1 + 1); // check, chevron, ip, release, ...
    });

    it('the empty-list row spans exactly the shown columns', () => {
      const withAll = renderColumns(['mac', 'ip', 'switchDetails', 'operatingSystem', 'faculty', 'blockType'], false, []);
      expect(withAll.querySelector('td.empty')!.getAttribute('colspan')).toBe('9');

      TestBed.resetTestingModule();
      const withTwo = renderColumns(['mac', 'ip'], true, []);
      expect(withTwo.querySelector('td.empty')!.getAttribute('colspan')).toBe('6'); // check, chevron, ... (3 fixed) + 2 columns + release time
    });

    it('Hebrew switch details keep dir=auto', () => {
      const el = renderColumns(['switchDetails']);
      expect(el.querySelector('tbody td[dir=auto]')).not.toBeNull();
    });
  });
});
