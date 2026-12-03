import { Pipe, PipeTransform } from '@angular/core';

/**
 * Time left until `releasedUntil`, as HH:MM:SS. Use it as  {{ station.releasedUntil | countdown: clock.now() }}.
 *
 * It is a pure pipe: the result depends only on its two inputs and it keeps no state and no timer.
 * Angular runs a pure pipe again whenever one of its inputs changes. The second input is the clock's `now`,
 * which changes every second, so the text updates every second. A station whose release time never changes
 * is still recalculated, because `now` did.
 *
 * Never negative: at or after the end it shows 00:00:00. A missing or invalid date shows --:--:--.
 */
@Pipe({ name: 'countdown' })
export class CountdownPipe implements PipeTransform {
  transform(releasedUntil: string | null | undefined, nowMs: number): string {
    const end = releasedUntil ? new Date(releasedUntil).getTime() : Number.NaN;
    if (!Number.isFinite(end) || !Number.isFinite(nowMs)) {
      return '--:--:--';
    }

    // Round up, so a full 10 hours shows 10:00:00 and 0.2 seconds left still shows 00:00:01.
    const seconds = Math.max(0, Math.ceil((end - nowMs) / 1000));
    const part = (n: number) => String(n).padStart(2, '0');
    return `${part(Math.floor(seconds / 3600))}:${part(Math.floor((seconds % 3600) / 60))}:${part(seconds % 60)}`;
  }
}
