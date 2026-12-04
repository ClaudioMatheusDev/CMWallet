import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

export interface ParteComposicao {
  id: number;
  nome: string;
  total: number;
  /** Participação no todo, de 0 a 100. */
  percentual: number;
  cor: string;
}

/**
 * Um todo dividido em partes: barra segmentada fina (sem texto, com 2px de respiro entre as partes)
 * e, abaixo, a legenda com nome, participação e valor de cada parte — a identidade nunca depende só da cor.
 */
@Component({
  selector: 'app-composicao',
  imports: [CurrencyPipe, DecimalPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'composicao' },
  template: `
    <div class="segbar" role="img" [attr.aria-label]="descricao()">
      @for (p of visiveis(); track p.id) {
        @if (p.percentual > 0) {
          <span
            class="segbar__part"
            [style.flex-grow]="p.percentual"
            [style.background]="p.cor"
            [title]="p.nome + ': ' + (p.percentual | number: '1.0-1') + '%'"
          ></span>
        }
      }
    </div>
    <ul class="legenda">
      @for (p of visiveis(); track p.id) {
        <li class="legenda__item">
          <span class="legenda__swatch" [style.background]="p.cor" aria-hidden="true"></span>
          <span class="legenda__nome">{{ p.nome }}</span>
          <span class="legenda__pct num">{{ p.percentual | number: '1.0-1' }}%</span>
          <span class="legenda__valor num">{{ p.total | currency: 'BRL' }}</span>
        </li>
      }
    </ul>
  `,
})
export class Composicao {
  readonly partes = input.required<ParteComposicao[]>();
  /** Acima disto, as menores partes são somadas em "Outras". */
  readonly limite = input(6);

  protected readonly visiveis = computed<ParteComposicao[]>(() => {
    const ordenadas = [...this.partes()].sort((a, b) => b.total - a.total);
    if (ordenadas.length <= this.limite()) return ordenadas;
    const principais = ordenadas.slice(0, this.limite() - 1);
    const resto = ordenadas.slice(this.limite() - 1);
    return [
      ...principais,
      {
        id: -1,
        nome: `Outras (${resto.length})`,
        total: resto.reduce((s, p) => s + p.total, 0),
        percentual: resto.reduce((s, p) => s + p.percentual, 0),
        cor: 'var(--serie-outros)',
      },
    ];
  });

  protected readonly descricao = computed(
    () =>
      'Composição: ' +
      this.visiveis()
        .map((p) => `${p.nome} ${p.percentual.toFixed(1).replace('.', ',')}%`)
        .join(', '),
  );
}
