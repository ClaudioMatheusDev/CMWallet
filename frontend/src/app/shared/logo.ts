import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Marca do CMWallet: uma linha de tendência ascendente sobre o selo verde. */
@Component({
  selector: 'app-logo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'brand' },
  template: `
    <span class="brand__mark" aria-hidden="true">
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor"
        stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round">
        <path d="M4 16.5 9.5 11l3.5 3.5L20 7.5" />
        <path d="M15 7.5h5v5" />
      </svg>
    </span>
    @if (comNome()) {
      <span class="brand__name">CMWallet</span>
    }
  `,
})
export class Logo {
  readonly comNome = input(true);
}
