import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Conta, Meta, TipoConta } from '../../core/models';
import { MetaForm } from './meta-form';

const conta: Conta = {
  contaId: 3,
  nome: 'Poupança',
  saldoInicial: 0,
  saldoAtual: 0,
  tipoConta: TipoConta.ContaPoupanca,
  dataCriacao: '2026-10-01T00:00:00Z',
  dataAtualizacao: '2026-10-01T00:00:00Z',
  versao: 'AAAAAAAAB9A=',
};

const meta: Meta = {
  metaId: 8,
  nome: 'Viagem',
  valorMeta: 1000,
  valorInicial: 100,
  valorAportado: 0,
  quantidadeAportes: 0,
  valorAtual: 100,
  dataMeta: '2027-01-31',
  contaId: 3,
  contaNome: 'Poupança',
  versao: 'AAAAAAAAB9E=',
};

describe('MetaForm', () => {
  let http: HttpTestingController;

  function criar(existente: Meta | null): ComponentFixture<MetaForm> {
    const fixture = TestBed.createComponent(MetaForm);
    fixture.componentRef.setInput('contas', [conta]);
    fixture.componentRef.setInput('meta', existente);
    fixture.detectChanges();
    return fixture;
  }

  function preencher(fixture: ComponentFixture<MetaForm>, id: string, valor: string): void {
    const campo = fixture.nativeElement.querySelector(`#${id}`) as HTMLInputElement;
    campo.value = valor;
    campo.dispatchEvent(new Event('input'));
  }

  function enviar(fixture: ComponentFixture<MetaForm>): void {
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [MetaForm],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('não envia sem nome e mostra o erro no campo', () => {
    const fixture = criar(null);
    preencher(fixture, 'meta-nome', '   ');
    preencher(fixture, 'meta-valor', '500');

    enviar(fixture);

    expect(fixture.nativeElement.textContent).toContain('Informe o nome da meta.');
    http.expectNone('/api/metas');
  });

  it('cria a meta com o nome sem espaços e a única conta já selecionada', () => {
    const fixture = criar(null);
    preencher(fixture, 'meta-nome', '  Reserva  ');
    preencher(fixture, 'meta-valor', '500');

    enviar(fixture);

    const requisicao = http.expectOne({ method: 'POST', url: '/api/metas' });
    expect(requisicao.request.body).toMatchObject({ nome: 'Reserva', valorMeta: 500, contaId: 3 });
    expect(requisicao.request.body.versao).toBeUndefined();
    requisicao.flush({ metaId: 9 });
  });

  it('na edição, devolve a versão lida para a API detectar alterações simultâneas', () => {
    const fixture = criar(meta);
    preencher(fixture, 'meta-nome', 'Viagem ao Chile');

    enviar(fixture);

    const requisicao = http.expectOne({ method: 'PUT', url: '/api/metas/8' });
    expect(requisicao.request.body).toMatchObject({ nome: 'Viagem ao Chile', versao: meta.versao });
    requisicao.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('mostra a mensagem da API quando o registro foi alterado por outra pessoa', () => {
    const fixture = criar(meta);

    enviar(fixture);
    http.expectOne({ method: 'PUT', url: '/api/metas/8' }).flush(
      { status: 409, title: 'Registro alterado', detail: 'Este registro foi alterado ou excluído depois que você o abriu.' },
      { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain(
      'Este registro foi alterado',
    );
  });
});
