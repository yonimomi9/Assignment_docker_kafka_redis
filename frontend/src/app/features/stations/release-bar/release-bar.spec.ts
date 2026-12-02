import { TestBed } from '@angular/core/testing';
import { ReleaseBar } from './release-bar';

describe('ReleaseBar', () => {
  function render(inputs: Record<string, unknown>) {
    const fixture = TestBed.createComponent(ReleaseBar);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    return { fixture, el, buttons: [...el.querySelectorAll<HTMLButtonElement>('button.release')] };
  }

  it('has the two buttons of the design: 10 Hours and 1 hour', () => {
    const { buttons } = render({ selectedCount: 1 });
    expect(buttons.map((b) => b.textContent?.trim())).toEqual(['10 Hours', '1 hour']);
  });

  it('the buttons are disabled when nothing is selected', () => {
    const { buttons } = render({ selectedCount: 0 });
    expect(buttons.every((b) => b.disabled)).toBe(true);
  });

  it('the buttons are enabled when something is selected', () => {
    const { buttons } = render({ selectedCount: 3 });
    expect(buttons.some((b) => b.disabled)).toBe(false);
  });

  it('the buttons are disabled while releasing', () => {
    const { buttons } = render({ selectedCount: 3, busy: true });
    expect(buttons.every((b) => b.disabled)).toBe(true);
  });

  it('shows how many are selected', () => {
    expect(render({ selectedCount: 3 }).el.textContent).toContain('3 selected');
  });

  it('emits 10 or 1 hours when a button is clicked', () => {
    const { fixture, buttons } = render({ selectedCount: 2 });
    const emitted: number[] = [];
    fixture.componentInstance.release.subscribe((h) => emitted.push(h));

    buttons[0].click();
    buttons[1].click();

    expect(emitted).toEqual([10, 1]);
  });

  it('a disabled button does not emit', () => {
    const { fixture, buttons } = render({ selectedCount: 0 });
    const emitted: number[] = [];
    fixture.componentInstance.release.subscribe((h) => emitted.push(h));

    buttons[1].click();

    expect(emitted).toEqual([]);
  });

  it('shows the result message as a status, and the error as an alert', () => {
    const ok = render({ selectedCount: 0, message: '2 released, 1 skipped' });
    expect(ok.el.querySelector('[role=status]')?.textContent).toContain('2 released, 1 skipped');
    expect(ok.el.querySelector('[role=alert]')).toBeNull();

    TestBed.resetTestingModule();
    const bad = render({ selectedCount: 2, error: 'Could not release' });
    expect(bad.el.querySelector('[role=alert]')?.textContent).toContain('Could not release');
  });
});
