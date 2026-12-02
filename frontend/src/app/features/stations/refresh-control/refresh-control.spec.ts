import { TestBed } from '@angular/core/testing';
import { RefreshControl } from './refresh-control';

describe('RefreshControl', () => {
  function render(inputs: Record<string, unknown> = {}) {
    const fixture = TestBed.createComponent(RefreshControl);
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    return {
      fixture,
      el,
      select: el.querySelector<HTMLSelectElement>('select')!,
      button: el.querySelector<HTMLButtonElement>('button.refresh')!,
    };
  }

  it('offers Off, 10 s, 30 s and 1 min', () => {
    const { select } = render();
    expect([...select.options].map((o) => o.textContent?.trim())).toEqual([
      'Off',
      'Every 10 s',
      'Every 30 s',
      'Every 1 min',
    ]);
  });

  it('selects the current period: 10 s by default', () => {
    expect(render().select.value).toBe('10');
    TestBed.resetTestingModule();
    expect(render({ seconds: 0 }).select.value).toBe('0');
  });

  it('emits the new period as a number when the selection changes', () => {
    const { fixture, select } = render();
    const emitted: number[] = [];
    fixture.componentInstance.secondsChange.subscribe((s) => emitted.push(s));

    select.value = '60';
    select.dispatchEvent(new Event('change'));
    select.value = '0';
    select.dispatchEvent(new Event('change'));

    expect(emitted).toEqual([60, 0]);
  });

  it('emits refresh when the button is clicked', () => {
    const { fixture, button } = render();
    let count = 0;
    fixture.componentInstance.refresh.subscribe(() => count++);

    button.click();

    expect(count).toBe(1);
  });

  it('while busy: the button shows a spinner, is marked busy, and a click does nothing', () => {
    const { fixture, el, button } = render({ busy: true });
    let count = 0;
    fixture.componentInstance.refresh.subscribe(() => count++);

    button.click();

    expect(el.querySelector('.spinner')).not.toBeNull();
    expect(button.getAttribute('aria-busy')).toBe('true');
    expect(button.getAttribute('aria-disabled')).toBe('true');
    expect(button.disabled).toBe(false); // keeps keyboard focus
    expect(count).toBe(0);
  });

  it('when not busy there is no spinner', () => {
    expect(render({ busy: false }).el.querySelector('.spinner')).toBeNull();
  });

  it('shows a small error message only when there is one', () => {
    expect(render().el.querySelector('.error')).toBeNull();
    TestBed.resetTestingModule();
    expect(render({ error: 'Could not refresh the list.' }).el.querySelector('.error')?.textContent).toContain(
      'Could not refresh',
    );
  });
});
