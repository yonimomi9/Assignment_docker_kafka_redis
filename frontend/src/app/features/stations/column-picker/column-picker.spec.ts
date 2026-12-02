import { TestBed } from '@angular/core/testing';
import { STATION_COLUMNS, StationSortBy } from '../station.model';
import { ColumnPicker } from './column-picker';

describe('ColumnPicker', () => {
  function render(visible: StationSortBy[] = STATION_COLUMNS.map((c) => c.key)) {
    const fixture = TestBed.createComponent(ColumnPicker);
    fixture.componentRef.setInput('columns', STATION_COLUMNS);
    fixture.componentRef.setInput('visible', new Set(visible));
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const trigger = el.querySelector<HTMLButtonElement>('button.trigger')!;
    const open = () => {
      trigger.click();
      fixture.detectChanges();
    };
    const panel = () => el.querySelector('.panel');
    const boxes = () => [...el.querySelectorAll<HTMLInputElement>('.panel input')];
    return { fixture, el, trigger, open, panel, boxes };
  }

  it('is closed at first, with a button that says so', () => {
    const { panel, trigger } = render();
    expect(panel()).toBeNull();
    expect(trigger.textContent?.trim()).toBe('Customize Columns');
    expect(trigger.getAttribute('aria-expanded')).toBe('false');
  });

  it('opens on click, with aria-expanded, and shows one checkbox per column', () => {
    const { open, panel, trigger, el } = render();

    open();

    expect(panel()).not.toBeNull();
    expect(trigger.getAttribute('aria-expanded')).toBe('true');
    const labels = [...el.querySelectorAll('.panel .item')].map((l) => l.textContent?.trim());
    expect(labels).toEqual(['Mac', 'IP', 'Switch details', 'Operating system', 'Faculty', 'Block type']);
  });

  it('the button opens and closes the panel', () => {
    const { open, panel } = render();
    open();
    open();
    expect(panel()).toBeNull();
  });

  it('checkboxes show what is visible', () => {
    const { open, boxes } = render(['mac', 'faculty']);
    open();
    expect(boxes().map((b) => b.checked)).toEqual([true, false, false, false, true, false]);
  });

  it('a click on a checkbox reports that column', () => {
    const { fixture, open, boxes } = render();
    const toggled: string[] = [];
    fixture.componentInstance.columnToggled.subscribe((k) => toggled.push(k));
    open();

    boxes()[4].click();

    expect(toggled).toEqual(['faculty']);
  });

  it('the last shown column is disabled so it cannot be unchecked', () => {
    const { open, boxes } = render(['ip']);
    open();
    expect(boxes().map((b) => b.disabled)).toEqual([false, true, false, false, false, false]);
  });

  it('with two or more shown, nothing is disabled', () => {
    const { open, boxes } = render(['ip', 'mac']);
    open();
    expect(boxes().some((b) => b.disabled)).toBe(false);
  });

  it('Reset reports a reset', () => {
    const { fixture, open, el } = render(['ip']);
    let count = 0;
    fixture.componentInstance.resetClicked.subscribe(() => count++);
    open();

    el.querySelector<HTMLButtonElement>('button.reset')!.click();

    expect(count).toBe(1);
  });

  it('Escape closes the panel and focus goes back to the button', () => {
    const { fixture, open, panel, trigger, boxes } = render();
    open();
    boxes()[2].focus();

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();

    expect(panel()).toBeNull();
    expect(document.activeElement).toBe(trigger);
  });

  it('a click outside closes the panel', () => {
    const { fixture, open, panel } = render();
    open();

    document.body.click();
    fixture.detectChanges();

    expect(panel()).toBeNull();
  });

  it('a click inside the panel keeps it open', () => {
    const { fixture, open, panel, el } = render();
    open();

    el.querySelector<HTMLElement>('.panel')!.click();
    fixture.detectChanges();

    expect(panel()).not.toBeNull();
  });

  it('tabbing out of the panel closes it', () => {
    const { fixture, open, panel, el } = render();
    open();
    const outside = document.createElement('button');
    document.body.appendChild(outside);

    el.querySelector('.picker')!.dispatchEvent(new FocusEvent('focusout', { bubbles: true, relatedTarget: outside }));
    fixture.detectChanges();
    outside.remove();

    expect(panel()).toBeNull();
  });

  it('Escape does nothing when the panel is closed', () => {
    const { fixture, panel } = render();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(panel()).toBeNull();
  });
});
