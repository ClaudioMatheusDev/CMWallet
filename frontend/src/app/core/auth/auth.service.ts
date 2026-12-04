import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, map, of, shareReplay, tap } from 'rxjs';
import { API_URL } from '../api';

export interface Usuario {
  email: string;
}

/**
 * Sessão do usuário. A API guarda a sessão num cookie HttpOnly (o JavaScript não lê nem guarda
 * token); aqui fica só quem está conectado, consultado em `/api/auth/eu`.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_URL)}/auth`;

  private readonly _usuario = signal<Usuario | null>(null);
  readonly usuario = this._usuario.asReadonly();
  readonly autenticado = computed(() => this._usuario() !== null);

  private verificacao$: Observable<boolean> | null = null;

  /** Consulta a sessão uma única vez por carregamento do app; as chamadas seguintes reaproveitam a resposta. */
  verificarSessao(): Observable<boolean> {
    this.verificacao$ ??= this.http.get<Usuario>(`${this.url}/eu`).pipe(
      tap((usuario) => this._usuario.set(usuario)),
      map(() => true),
      catchError(() => {
        this._usuario.set(null);
        return of(false);
      }),
      shareReplay(1),
    );
    return this.verificacao$;
  }

  entrar(email: string, senha: string, lembrar: boolean): Observable<Usuario> {
    return this.http
      .post<Usuario>(`${this.url}/login`, { email, senha, lembrar })
      .pipe(tap((usuario) => this.definirSessao(usuario)));
  }

  cadastrar(email: string, senha: string): Observable<Usuario> {
    return this.http
      .post<Usuario>(`${this.url}/cadastro`, { email, senha })
      .pipe(tap((usuario) => this.definirSessao(usuario)));
  }

  sair(): Observable<void> {
    return this.http.post<void>(`${this.url}/sair`, null).pipe(
      catchError(() => of(undefined)),
      tap(() => this.encerrarLocalmente()),
    );
  }

  /** Esquece a sessão sem chamar a API (por exemplo, quando ela já respondeu 401). */
  encerrarLocalmente(): void {
    this.definirSessao(null);
  }

  private definirSessao(usuario: Usuario | null): void {
    this._usuario.set(usuario);
    this.verificacao$ = of(usuario !== null);
  }
}
