import { CurrencyPipe, DatePipe, DecimalPipe, formatDate } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  LOCALE_ID,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subscription, forkJoin, map } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { COR_OUTROS, mapaDeCores } from '../../core/cores';
import { intervaloDoMes, somarMeses } from '../../core/datas';
import { mensagemDeErro } from '../../core/http-error';
import { Categoria, Conta, Meta, Resumo, TipoConta, TipoMovimento, Transacao } from '../../core/models';
import { rotuloTipoConta, soma } from '../../core/rotulos';
import { CategoriasService } from '../../core/services/categorias.service';
import { ContasService } from '../../core/services/contas.service';
import { MetasService } from '../../core/services/metas.service';
import { ResumoService } from '../../core/services/resumo.service';
import { TransacoesService } from '../../core/services/transacoes.service';
import { AnelProgresso } from '../../shared/anel-progresso';
import { Composicao, ParteComposicao } from '../../shared/composicao';
import { EmptyState } from '../../shared/empty-state';
import { FluxoCaixa, PontoFluxo } from '../../shared/fluxo-caixa';
import { Icon, NomeIcone } from '../../shared/icon';
import { PageHeader } from '../../shared/page-header';
import { resumirMeta } from '../metas/resumo-meta';

interface DadosPainel {
  contas: Conta[];
  metas: Meta[];
  categorias: Categoria[];
  /** Os 6 meses até o mês de referência, do mais antigo ao mais recente. */
  resumos: Resumo[];
  recentes: Transacao[];
}

interface Variacao {
  /** Diferença percentual em relação ao mês anterior. */
  percentual: number;
  sentido: 'alta' | 'baixa' | 'estavel';
  /** Se a variação é boa para o usuário (ex.: saídas caindo). */
  favoravel: boolean;
}

const MESES_NO_GRAFICO = 6;

function primeiroDia(data: Date): Date {
  return new Date(data.getFullYear(), data.getMonth(), 1);
}

@Component({
  selector: 'app-visao-geral',
  imports: [
    CurrencyPipe,
    DatePipe,
    DecimalPipe,
    RouterLink,
    PageHeader,
    EmptyState,
    Icon,
    FluxoCaixa,
    Composicao,
    AnelProgresso,
  ],
  templateUrl: './visao-geral.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class VisaoGeral {
  private readonly contasService = inject(ContasService);
  private readonly metasService = inject(MetasService);
  private readonly categoriasService = inject(CategoriasService);
  private readonly resumoService = inject(ResumoService);
  private readonly transacoesService = inject(TransacoesService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly locale = inject(LOCALE_ID);

  protected readonly TipoMovimento = TipoMovimento;
  protected readonly rotuloTipoConta = rotuloTipoConta;

  private readonly hoje = new Date();
  /** Primeiro dia do mês exibido. */
  protected readonly referencia = signal(primeiroDia(this.hoje));
  protected readonly ehMesAtual = computed(
    () => this.referencia().getTime() === primeiroDia(this.hoje).getTime(),
  );
  protected readonly nomeMes = computed(() => this.formatar(this.referencia(), "MMMM 'de' y"));
  protected readonly nomeMesTitulo = computed(
    () => this.nomeMes().charAt(0).toUpperCase() + this.nomeMes().slice(1),
  );
  private readonly nomeMesAnterior = computed(() =>
    this.formatar(somarMeses(this.referencia(), -1), 'MMMM'),
  );

  protected readonly saudacao = computed(() => {
    const hora = this.hoje.getHours();
    const periodo = hora < 12 ? 'Bom dia' : hora < 18 ? 'Boa tarde' : 'Boa noite';
    const email = this.auth.usuario()?.email ?? '';
    const nome = email.split('@')[0].split(/[._-]/)[0];
    return nome ? `${periodo}, ${nome[0].toUpperCase()}${nome.slice(1)}` : periodo;
  });

  protected readonly estado = signal<'carregando' | 'erro' | 'pronto'>('carregando');
  /** Recarregando ao trocar de mês: mantém o conteúdo atual visível, esmaecido. */
  protected readonly atualizando = signal(false);
  protected readonly erro = signal('');
  private readonly dados = signal<DadosPainel>({
    contas: [],
    metas: [],
    categorias: [],
    resumos: [],
    recentes: [],
  });
  private carregamento?: Subscription;

  protected readonly contas = computed(() =>
    [...this.dados().contas].sort((a, b) => b.saldoAtual - a.saldoAtual),
  );
  protected readonly recentes = computed(() => this.dados().recentes);
  protected readonly resumo = computed<Resumo | null>(() => this.dados().resumos.at(-1) ?? null);
  private readonly resumoAnterior = computed<Resumo | null>(() => this.dados().resumos.at(-2) ?? null);

  private readonly cores = computed(() => mapaDeCores(this.dados().categorias));
  protected corDaCategoria(categoriaId: number): string {
    return this.cores().get(categoriaId) ?? COR_OUTROS;
  }

  protected readonly saldoTotal = computed(() => soma(this.contas().map((c) => c.saldoAtual)));

  protected readonly fluxo = computed<PontoFluxo[]>(() =>
    this.dados().resumos.map((r) => {
      const inicio = new Date(`${r.dataInicio.slice(0, 10)}T00:00:00`);
      return {
        chave: r.dataInicio.slice(0, 7),
        rotulo: this.formatar(inicio, 'MMM').replace('.', ''),
        rotuloCompleto: this.formatar(inicio, "MMMM 'de' y"),
        entradas: r.totalEntradas,
        saidas: r.totalSaidas,
      };
    }),
  );
  protected readonly chaveReferencia = computed(() =>
    intervaloDoMes(this.referencia()).inicio.slice(0, 7),
  );
  protected readonly temMovimentoNoPeriodo = computed(() =>
    this.fluxo().some((p) => p.entradas > 0 || p.saidas > 0),
  );

  protected readonly gastosPorCategoria = computed<ParteComposicao[]>(() =>
    (this.resumo()?.categorias ?? [])
      .filter((c) => c.tipo === TipoMovimento.Saida && c.total > 0)
      .map((c) => ({
        id: c.categoriaId,
        nome: c.nome,
        total: c.total,
        percentual: c.percentual,
        cor: this.corDaCategoria(c.categoriaId),
      })),
  );

  protected readonly variacoes = computed(() => {
    const atual = this.resumo();
    const anterior = this.resumoAnterior();
    return {
      entradas: this.variar(atual?.totalEntradas, anterior?.totalEntradas, true),
      saidas: this.variar(atual?.totalSaidas, anterior?.totalSaidas, false),
      resultado: this.variar(atual?.resultado, anterior?.resultado, true),
    };
  });
  protected readonly comparacao = computed(() => `vs. ${this.nomeMesAnterior()}`);

  protected readonly metas = computed(() =>
    this.dados()
      .metas.map((m) => resumirMeta(m, this.hoje))
      .filter((m) => m.situacao !== 'concluida')
      .sort((a, b) => a.meta.dataMeta.localeCompare(b.meta.dataMeta))
      .slice(0, 4),
  );

  constructor() {
    this.carregar();
  }

  protected mudarMes(delta: number): void {
    this.referencia.update((r) => primeiroDia(somarMeses(r, delta)));
    this.carregar();
  }

  protected irParaMesAtual(): void {
    this.referencia.set(primeiroDia(this.hoje));
    this.carregar();
  }

  protected carregar(): void {
    if (this.estado() === 'pronto') {
      this.atualizando.set(true);
    } else {
      this.estado.set('carregando');
    }

    const meses = Array.from({ length: MESES_NO_GRAFICO }, (_, i) =>
      intervaloDoMes(somarMeses(this.referencia(), i - (MESES_NO_GRAFICO - 1))),
    );

    this.carregamento?.unsubscribe();
    this.carregamento = forkJoin({
      contas: this.contasService.listar(),
      metas: this.metasService.listar(),
      categorias: this.categoriasService.listar(),
      resumos: forkJoin(
        meses.map((m) => this.resumoService.obter({ dataInicio: m.inicio, dataFim: m.fim })),
      ),
      recentes: this.transacoesService
        .listar({ pagina: 1, tamanhoPagina: 6 })
        .pipe(map((pagina) => pagina.itens)),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (dados) => {
          this.dados.set(dados);
          this.estado.set('pronto');
          this.atualizando.set(false);
        },
        error: (erro: unknown) => {
          this.erro.set(mensagemDeErro(erro, 'Não foi possível carregar o resumo.'));
          this.estado.set('erro');
          this.atualizando.set(false);
        },
      });
  }

  protected iconeConta(tipo: TipoConta): NomeIcone {
    return tipo === TipoConta.Dinheiro ? 'dinheiro' : tipo === TipoConta.ContaPoupanca ? 'poupanca' : 'contas';
  }

  protected lancamentos(quantidade: number): string {
    return quantidade === 1 ? '1 lançamento' : `${quantidade} lançamentos`;
  }

  private variar(
    atual: number | undefined,
    anterior: number | undefined,
    altaEhBoa: boolean,
  ): Variacao | null {
    if (atual == null || anterior == null || anterior === 0) return null;
    const percentual = ((atual - anterior) / Math.abs(anterior)) * 100;
    const sentido = Math.abs(percentual) < 0.5 ? 'estavel' : percentual > 0 ? 'alta' : 'baixa';
    return {
      percentual: Math.abs(percentual),
      sentido,
      favoravel: sentido === 'estavel' || (sentido === 'alta') === altaEhBoa,
    };
  }

  private formatar(data: Date, formato: string): string {
    return formatDate(data, formato, this.locale);
  }
}
