import { Categoria } from './models';

/** Quantidade de cores categóricas validadas (tokens `--serie-1` a `--serie-8`). */
export const CORES_CATEGORICAS = 8;
export const COR_OUTROS = 'var(--serie-outros)';

/**
 * Cor de cada categoria. A cor segue a categoria, não a posição num ranking: é a ordem de criação
 * dentro do mesmo tipo (entrada ou saída), então filtrar ou reordenar uma lista nunca repinta as
 * demais. A partir da 9ª categoria de um tipo, todas usam o cinza de "outros" (a paleta não recicla).
 */
export function mapaDeCores(categorias: readonly Categoria[]): Map<number, string> {
  const mapa = new Map<number, string>();
  const porTipo = new Map<number, Categoria[]>();
  for (const categoria of categorias) {
    porTipo.set(categoria.tipo, [...(porTipo.get(categoria.tipo) ?? []), categoria]);
  }
  for (const doTipo of porTipo.values()) {
    [...doTipo]
      .sort((a, b) => a.categoriaId - b.categoriaId)
      .forEach((categoria, indice) =>
        mapa.set(
          categoria.categoriaId,
          indice < CORES_CATEGORICAS ? `var(--serie-${indice + 1})` : COR_OUTROS,
        ),
      );
  }
  return mapa;
}

/** Iniciais para avatares (ex.: "claudio.silva@…" → "CS"). */
export function iniciais(texto: string): string {
  const partes = texto
    .split('@')[0]
    .split(/[\s._-]+/)
    .filter(Boolean);
  return ((partes[0]?.[0] ?? '') + (partes[1]?.[0] ?? '')).toUpperCase() || '?';
}
