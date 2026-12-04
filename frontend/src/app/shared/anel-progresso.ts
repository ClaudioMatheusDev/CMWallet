import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Medidor circular de progresso (0 a 100), com o percentual no centro. */
@Component({
  selector: 'app-anel-progresso',
  imports: [DecimalPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'anel',
    role: 'progressbar',
    'aria-valuemin': '0',
    'aria-valuemax': '100',
    '[attr.aria-valuenow]': 'valorArredondado()',
    '[attr.aria-label]': 'rotulo()',
    '[class.anel--completo]': 'valor() >= 100',
    '[class.anel--alerta]': 'alerta()',
    '[style.width.px]': 'tamanho()',
    '[style.height.px]': 'tamanho()',
  },
  template: `
    <svg [attr.viewBox]="'0 0 ' + tamanho() + ' ' + tamanho()" aria-hidden="true">
      <circle class="anel__trilha" [attr.cx]="centro()" [attr.cy]="centro()" [attr.r]="raio()"
        [attr.stroke-width]="espessura()" />
      <circle class="anel__valor" [attr.cx]="centro()" [attr.cy]="centro()" [attr.r]="raio()"
        [attr.stroke-width]="espessura()" [attr.stroke-dasharray]="circunferencia()"
        [attr.stroke-dashoffset]="deslocamento()" [attr.transform]="'rotate(-90 ' + centro() + ' ' + centro() + ')'" />
    </svg>
    @if (mostrarValor()) {
      <span class="anel__texto num">{{ valor() | number: '1.0-0' }}%</span>
    }
  `,
})
export class AnelProgresso {
  readonly valor = input.required<number>();
  readonly tamanho = input(64);
  readonly espessura = input(6);
  readonly rotulo = input('Progresso');
  readonly alerta = input(false);
  readonly mostrarValor = input(true);

  protected readonly valorArredondado = computed(() => Math.round(this.valor()));
  protected readonly centro = computed(() => this.tamanho() / 2);
  protected readonly raio = computed(() => (this.tamanho() - this.espessura()) / 2);
  protected readonly circunferencia = computed(() => 2 * Math.PI * this.raio());
  protected readonly deslocamento = computed(
    () => this.circunferencia() * (1 - Math.max(0, Math.min(100, this.valor())) / 100),
  );
}
