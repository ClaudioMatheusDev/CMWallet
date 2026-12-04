import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Categoria, Conta, Meta, TipoConta, TipoMovimento } from '../../core/models';
import { TransacaoForm } from './transacao-form';

const conta = (contaId: number, nome: string): Conta => ({
  contaId,
  nome,
  saldoInicial: 0,
  saldoAtual: 0,
  tipoConta: TipoConta.ContaCorrente,
  dataCriacao: '2026-10-01T00:00:00Z',
  dataAtualizacao: '2026-10-01T00:00:00Z',
  versao: 'AA==',
});
const meta = (metaId: number, nome: string, contaId: number): Meta => ({
  metaId,
  nome,
  valorMeta: 1000,
  valorInicial: 0,
  valorAportado: 0,
  quantidadeAportes: 0,
  valorAtual: 0,
  dataMeta: '2027-01-01',
  contaId,
  contaNome: '',
  versao: 'AA==',
});
const salario: Categoria = { categoriaId: 2, nome: 'Salário', tipo: TipoMovimento.Entrada, versao: 'AA==' };

describe('TransacaoForm (metas)', () => {
  let http: HttpTestingController;
  let fixture: ComponentFixture<TransacaoForm>;

  const opcoesDeMeta = () =>
    Array.from(fixture.nativeElement.querySelectorAll('#tx-meta option') as NodeListOf<HTMLOptionElement>).map(
      (o) => o.textContent?.trim(),
    );

  function escolher(id: string, indice: number): void {
    const select = fixture.nativeElement.querySelector(`#${id}`) as HTMLSelectElement;
    select.selectedIndex = indice;
    select.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [TransacaoForm],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(TransacaoForm);
    fixture.componentRef.setInput('contas', [conta(1, 'Corrente'), conta(2, 'Poupança')]);
    fixture.componentRef.setInput('categorias', [salario]);
    fixture.componentRef.setInput('metas', [meta(7, 'Viagem', 2), meta(8, 'Carro', 1)]);
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('mostra só as metas da conta escolhida', () => {
    expect(fixture.nativeElement.querySelector('#tx-meta')).toBeNull();

    escolher('tx-conta', 2); // Poupança

    expect(opcoesDeMeta()).toEqual(['Nenhuma', 'Viagem']);
  });

  it('ao trocar de conta, desfaz a escolha de uma meta de outra conta', () => {
    escolher('tx-conta', 2); // Poupança
    escolher('tx-meta', 1); // Viagem
    escolher('tx-conta', 1); // Corrente

    expect(opcoesDeMeta()).toEqual(['Nenhuma', 'Carro']);
    expect((fixture.nativeElement.querySelector('#tx-meta') as HTMLSelectElement).selectedIndex).toBe(0);
  });
});
