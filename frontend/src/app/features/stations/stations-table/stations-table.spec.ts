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
});
