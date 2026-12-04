import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';
import { AuthService } from './core/auth/auth.service';

describe('App', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  it('sem sessão, não mostra a navegação do app', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).querySelector('.sidebar')).toBeNull();
  });

  it('com sessão, mostra a marca, a navegação e o usuário conectado', async () => {
    TestBed.inject(AuthService).verificarSessao().subscribe();
    http.expectOne('/api/auth/eu').flush({ email: 'ana@exemplo.com' });

    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const elemento = fixture.nativeElement as HTMLElement;

    expect(elemento.querySelector('.sidebar .brand__name')?.textContent).toContain('CMWallet');
    const rotulos = Array.from(elemento.querySelectorAll('.nav__link')).map((link) =>
      link.textContent?.trim(),
    );
    expect(rotulos).toEqual(['Visão geral', 'Transações', 'Metas', 'Contas', 'Categorias']);
    expect(elemento.querySelector('.sidebar__user')?.textContent).toContain('ana@exemplo.com');
  });
});
