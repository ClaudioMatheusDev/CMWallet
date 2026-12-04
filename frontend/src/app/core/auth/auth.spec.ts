import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { destinoSeguro } from './guards';
import { sessaoInterceptor } from './sessao.interceptor';

describe('destinoSeguro', () => {
  it('aceita caminhos internos e recusa endereços externos', () => {
    expect(destinoSeguro('/metas?x=1')).toBe('/metas?x=1');
    expect(destinoSeguro(null)).toBe('/');
    expect(destinoSeguro('https://site-malicioso.com')).toBe('/');
    expect(destinoSeguro('//site-malicioso.com')).toBe('/');
  });
});

describe('AuthService e sessaoInterceptor', () => {
  let http: HttpTestingController;
  let auth: AuthService;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([sessaoInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
    router = TestBed.inject(Router);
  });

  afterEach(() => http.verify());

  it('consulta a sessão uma vez só', () => {
    const respostas: boolean[] = [];
    auth.verificarSessao().subscribe((r) => respostas.push(r));
    http.expectOne('/api/auth/eu').flush({ email: 'ana@exemplo.com' });
    auth.verificarSessao().subscribe((r) => respostas.push(r));

    expect(respostas).toEqual([true, true]);
    expect(auth.usuario()?.email).toBe('ana@exemplo.com');
  });

  it('sem sessão, informa não autenticado', () => {
    let resposta: boolean | undefined;
    auth.verificarSessao().subscribe((r) => (resposta = r));
    http.expectOne('/api/auth/eu').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(resposta).toBe(false);
    expect(auth.autenticado()).toBe(false);
  });

  it('quando a API responde 401 durante o uso, encerra a sessão e leva ao login', () => {
    auth.entrar('ana@exemplo.com', 'senha-123', true).subscribe();
    http.expectOne('/api/auth/login').flush({ email: 'ana@exemplo.com' });
    const navegar = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    TestBed.inject(HttpClient).get('/api/contas').subscribe({ error: () => undefined });
    http.expectOne('/api/contas').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.autenticado()).toBe(false);
    expect(navegar).toHaveBeenCalledWith(['/entrar'], { queryParams: { retorno: '/' } });
  });

  it('não redireciona no 401 das próprias rotas de autenticação (senha errada)', () => {
    const navegar = vi.spyOn(router, 'navigate');

    auth.entrar('ana@exemplo.com', 'errada', true).subscribe({ error: () => undefined });
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(navegar).not.toHaveBeenCalled();
  });
});
