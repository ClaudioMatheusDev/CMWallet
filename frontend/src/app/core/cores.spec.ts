import { COR_OUTROS, iniciais, mapaDeCores } from './cores';
import { Categoria, TipoMovimento } from './models';

const categoria = (categoriaId: number, tipo: TipoMovimento): Categoria => ({
  categoriaId,
  nome: `C${categoriaId}`,
  tipo,
  versao: '',
});

describe('mapaDeCores', () => {
  it('pinta pela ordem de criação dentro de cada tipo, sem depender da ordem da lista', () => {
    const mapa = mapaDeCores([
      categoria(7, TipoMovimento.Saida),
      categoria(2, TipoMovimento.Entrada),
      categoria(3, TipoMovimento.Saida),
    ]);

    expect(mapa.get(3)).toBe('var(--serie-1)');
    expect(mapa.get(7)).toBe('var(--serie-2)');
    expect(mapa.get(2)).toBe('var(--serie-1)');
  });

  it('não recicla a paleta: da 9ª categoria em diante usa a cor de "outros"', () => {
    const saidas = Array.from({ length: 10 }, (_, i) => categoria(i + 1, TipoMovimento.Saida));
    const mapa = mapaDeCores(saidas);

    expect(mapa.get(8)).toBe('var(--serie-8)');
    expect(mapa.get(9)).toBe(COR_OUTROS);
    expect(mapa.get(10)).toBe(COR_OUTROS);
  });
});

describe('iniciais', () => {
  it('usa as duas primeiras partes do nome do e-mail', () => {
    expect(iniciais('claudio.silva@exemplo.com')).toBe('CS');
    expect(iniciais('ana@exemplo.com')).toBe('A');
  });
});
