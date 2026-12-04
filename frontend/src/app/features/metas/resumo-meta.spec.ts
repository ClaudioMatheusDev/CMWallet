import { Meta } from '../../core/models';
import { resumirMeta } from './resumo-meta';

const base: Meta = {
  metaId: 1,
  nome: 'Viagem',
  valorMeta: 1000,
  valorInicial: 50,
  valorAportado: 200,
  quantidadeAportes: 2,
  valorAtual: 250,
  dataMeta: '2026-10-22',
  contaId: 3,
  contaNome: 'Poupança',
  versao: 'AAAAAAAAB9E=',
};
const hoje = new Date(2026, 9, 12, 21, 0);

describe('resumirMeta', () => {
  it('calcula progresso, restante e prazo de uma meta em andamento', () => {
    const resumo = resumirMeta(base, hoje);

    expect(resumo.conta).toBe('Poupança');
    expect(resumo.percentual).toBe(25);
    expect(resumo.restante).toBe(750);
    expect(resumo.situacao).toBe('andamento');
    expect(resumo.prazo).toBe('Faltam 10 dias');
  });

  it('considera concluída quando o valor guardado atinge o objetivo, mesmo após o prazo', () => {
    const resumo = resumirMeta({ ...base, valorAtual: 1200, dataMeta: '2026-01-01' }, hoje);

    expect(resumo.situacao).toBe('concluida');
    expect(resumo.percentual).toBe(100);
    expect(resumo.restante).toBe(0);
    expect(resumo.prazo).toBe('Meta atingida');
  });

  it('marca como vencida quando o prazo passou sem atingir o valor', () => {
    const resumo = resumirMeta({ ...base, dataMeta: '2026-10-11' }, hoje);

    expect(resumo.situacao).toBe('vencida');
    expect(resumo.prazo).toBe('Venceu ontem');
  });
});
