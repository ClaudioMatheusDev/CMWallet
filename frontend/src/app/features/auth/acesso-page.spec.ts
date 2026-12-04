import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { AcessoPage, ModoAcesso } from './acesso-page';

describe('AcessoPage', () => {
  let http: HttpTestingController;

  function criar(modo: ModoAcesso, retorno?: string): ComponentFixture<AcessoPage> {
    TestBed.configureTestingModule({
      imports: [AcessoPage],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              data: { modo },
              queryParamMap: convertToParamMap(retorno ? { retorno } : {}),
            },
          },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(AcessoPage);
    fixture.detectChanges();
    return fixture;
  }

  function preencher(fixture: ComponentFixture<AcessoPage>, email: string, senha: string): void {
    for (const [id, valor] of [['acesso-email', email], ['acesso-senha', senha]]) {
      const campo = fixture.nativeElement.querySelector(`#${id}`) as HTMLInputElement;
      campo.value = valor;
      campo.dispatchEvent(new Event('input'));
    }
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    fixture.detectChanges();
  }

  afterEach(() => http.verify());

  it('entra e volta para a tela de onde veio', () => {
    const fixture = criar('entrar', '/metas');
    const navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    preencher(fixture, ' ana@exemplo.com ', 'senha-123');

    const requisicao = http.expectOne('/api/auth/login');
    expect(requisicao.request.body).toEqual({ email: 'ana@exemplo.com', senha: 'senha-123', lembrar: true });
    requisicao.flush({ email: 'ana@exemplo.com' });
    expect(navegar).toHaveBeenCalledWith('/metas');
  });

  it('mostra a mensagem da API quando o login falha', () => {
    const fixture = criar('entrar');

    preencher(fixture, 'ana@exemplo.com', 'senha-errada');
    http.expectOne('/api/auth/login').flush(
      { status: 401, detail: 'E-mail ou senha incorretos.' },
      { status: 401, statusText: 'Unauthorized' },
    );
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent).toContain(
      'E-mail ou senha incorretos.',
    );
  });

  it('no cadastro, valida a senha antes de chamar a API', () => {
    const fixture = criar('cadastro');

    preencher(fixture, 'ana@exemplo.com', '123');

    expect(fixture.nativeElement.textContent).toContain('A senha deve ter pelo menos 8 caracteres.');
    http.expectNone('/api/auth/cadastro');
  });

  it('no cadastro, cria a conta e entra no app', () => {
    const fixture = criar('cadastro');
    const navegar = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    preencher(fixture, 'ana@exemplo.com', 'senha-segura-1');

    http.expectOne({ method: 'POST', url: '/api/auth/cadastro' }).flush({ email: 'ana@exemplo.com' }, { status: 201, statusText: 'Created' });
    expect(navegar).toHaveBeenCalledWith('/');
  });
});
