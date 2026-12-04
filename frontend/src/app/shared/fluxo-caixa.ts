import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export interface PontoFluxo {
  chave: string;
  /** Rótulo curto do eixo (ex.: "dez"). */
  rotulo: string;
  /** Nome completo para a dica e a tabela (ex.: "dezembro de 2026"). */
  rotuloCompleto: string;
  entradas: number;
  saidas: number;
}

const compacto = new Intl.NumberFormat('pt-BR', { notation: 'compact', maximumFractionDigits: 1 });

/** Arredonda para cima até um valor "redondo" (1, 2, 2,5 ou 5 × 10ⁿ), para os rótulos do eixo. */
function tetoRedondo(valor: number): number {
  if (valor <= 0) return 1000;
  const potencia = 10 ** Math.floor(Math.log10(valor));
  const passo = [1, 2, 2.5, 5, 10].find((m) => m * potencia >= valor) ?? 10;
  return passo * potencia;
}

/**
 * Colunas agrupadas de entradas e saídas por mês, em HTML/CSS. Um único eixo, colunas finas com
 * cantos arredondados só na ponta, dica ao passar o mouse ou focar, e uma tabela equivalente para
 * leitores de tela.
 */
@Component({
  selector: 'app-fluxo-caixa',
  imports: [CurrencyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'fluxo' },
  template: `
    <div class="fluxo__plot" aria-hidden="true">
      <div class="fluxo__grid">
        @for (tick of ticks(); track tick.valor) {
          <div class="fluxo__tick" [style.bottom.%]="tick.posicao">
            <span class="fluxo__tick-label num">{{ tick.rotulo }}</span>
          </div>
        }
      </div>
      <div class="fluxo__cols">
        @for (p of pontos(); track p.chave) {
          <div class="fluxo__col" [class.fluxo__col--atual]="p.chave === selecionado()" tabindex="-1">
            <div class="fluxo__bars">
              <span class="fluxo__bar fluxo__bar--entradas" [style.height.%]="altura(p.entradas)"></span>
              <span class="fluxo__bar fluxo__bar--saidas" [style.height.%]="altura(p.saidas)"></span>
            </div>
            <span class="fluxo__label">{{ p.rotulo }}</span>
            <div class="fluxo__tip" role="presentation">
              <strong class="fluxo__tip-title">{{ p.rotuloCompleto }}</strong>
              <span class="fluxo__tip-row">
                <i class="swatch swatch--entradas"></i>Entradas
                <b class="num">{{ p.entradas | currency: 'BRL' }}</b>
              </span>
              <span class="fluxo__tip-row">
                <i class="swatch swatch--saidas"></i>Saídas
                <b class="num">{{ p.saidas | currency: 'BRL' }}</b>
              </span>
              <span class="fluxo__tip-row fluxo__tip-row--total">
                Resultado
                <b class="num">{{ p.entradas - p.saidas | currency: 'BRL' }}</b>
              </span>
            </div>
          </div>
        }
      </div>
    </div>

    <table class="visually-hidden">
      <caption>Entradas e saídas por mês</caption>
      <thead>
        <tr><th scope="col">Mês</th><th scope="col">Entradas</th><th scope="col">Saídas</th></tr>
      </thead>
      <tbody>
        @for (p of pontos(); track p.chave) {
          <tr>
            <th scope="row">{{ p.rotuloCompleto }}</th>
            <td>{{ p.entradas | currency: 'BRL' }}</td>
            <td>{{ p.saidas | currency: 'BRL' }}</td>
          </tr>
        }
      </tbody>
    </table>
  `,
})
export class FluxoCaixa {
  readonly pontos = input.required<PontoFluxo[]>();
  readonly selecionado = input<string | null>(null);

  private readonly maximo = computed(() =>
    tetoRedondo(Math.max(0, ...this.pontos().flatMap((p) => [p.entradas, p.saidas]))),
  );

  protected readonly ticks = computed(() =>
    [0, 1, 2, 3, 4].map((i) => {
      const valor = (this.maximo() / 4) * i;
      return { valor, posicao: i * 25, rotulo: valor === 0 ? '0' : compacto.format(valor) };
    }),
  );

  protected altura(valor: number): number {
    return Math.max(0, Math.min(100, (valor / this.maximo()) * 100));
  }
}
