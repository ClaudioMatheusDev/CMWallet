export enum TipoConta {
  ContaCorrente = 1,
  ContaPoupanca = 2,
  Dinheiro = 3,
}

export enum TipoMovimento {
  Entrada = 1,
  Saida = 2,
}

export interface Conta {
  contaId: number;
  nome: string;
  saldoInicial: number;
  /** Saldo inicial + entradas pagas − saídas pagas, calculado pela API. */
  saldoAtual: number;
  tipoConta: TipoConta;
  dataCriacao: string;
  dataAtualizacao: string;
  /** Versão do registro (base64), devolvida na atualização para detectar edições simultâneas. */
  versao: string;
}

export interface ContaInput {
  nome: string;
  saldoInicial: number;
  tipoConta: TipoConta;
  /** Versão lida do registro; só na atualização. */
  versao?: string;
}

export interface Categoria {
  categoriaId: number;
  nome: string;
  tipo: TipoMovimento;
  /** Versão do registro (base64), devolvida na atualização para detectar edições simultâneas. */
  versao: string;
}

export interface CategoriaInput {
  nome: string;
  tipo: TipoMovimento;
  /** Versão lida do registro; só na atualização. */
  versao?: string;
}

export interface Transacao {
  transacaoId: number;
  descricao: string;
  valor: number;
  data: string;
  tipo: TipoMovimento;
  categoriaId: number;
  categoriaNome: string;
  contaId: number;
  contaNome: string;
  pago: boolean;
  /** Meta da qual a transação é aporte (entrada) ou resgate (saída). */
  metaId: number | null;
  metaNome: string | null;
  /** Versão do registro (base64), devolvida na atualização para detectar edições simultâneas. */
  versao: string;
}

export interface TransacaoInput {
  descricao: string;
  valor: number;
  /** Data no formato `yyyy-MM-dd`. */
  data: string;
  tipo: TipoMovimento;
  categoriaId: number;
  contaId: number;
  pago: boolean;
  metaId: number | null;
  /** Versão lida do registro; só na atualização. */
  versao?: string;
}

/** Datas no formato `yyyy-MM-dd`; `dataFim` é inclusiva. */
export interface FiltroTransacoes {
  contaId?: number;
  categoriaId?: number;
  tipo?: TipoMovimento;
  metaId?: number;
  dataInicio?: string;
  dataFim?: string;
  pagina: number;
  tamanhoPagina: number;
}

export interface Pagina<T> {
  itens: T[];
  pagina: number;
  tamanhoPagina: number;
  total: number;
  totalPaginas: number;
}

export interface Meta {
  metaId: number;
  nome: string;
  valorMeta: number;
  /** Valor guardado antes de acompanhar a meta pelo app. */
  valorInicial: number;
  /** Entradas pagas ligadas à meta menos saídas pagas (resgates). */
  valorAportado: number;
  quantidadeAportes: number;
  /** `valorInicial + valorAportado`, calculado pela API. */
  valorAtual: number;
  dataMeta: string;
  contaId: number;
  contaNome: string;
  /** Versão do registro (base64), devolvida na atualização para detectar edições simultâneas. */
  versao: string;
}

/** Datas no formato `yyyy-MM-dd`, ambas inclusivas. Sem datas, a API usa o mês corrente. */
export interface FiltroResumo {
  dataInicio?: string;
  dataFim?: string;
  contaId?: number;
}

export interface Resumo {
  dataInicio: string;
  dataFim: string;
  totalEntradas: number;
  totalSaidas: number;
  resultado: number;
  quantidadeEntradas: number;
  quantidadeSaidas: number;
  entradasPendentes: number;
  quantidadeEntradasPendentes: number;
  saidasPendentes: number;
  quantidadeSaidasPendentes: number;
  categorias: ResumoCategoria[];
}

export interface ResumoCategoria {
  categoriaId: number;
  nome: string;
  tipo: TipoMovimento;
  total: number;
  quantidade: number;
  /** Participação no total do mesmo tipo, de 0 a 100. */
  percentual: number;
}

export interface MetaInput {
  nome: string;
  valorMeta: number;
  valorInicial: number;
  /** Data no formato `yyyy-MM-dd`. */
  dataMeta: string;
  contaId: number;
  /** Versão lida do registro; só na atualização. */
  versao?: string;
}
