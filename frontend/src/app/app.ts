import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from './core/auth/auth.service';
import { ConfirmDialog } from './shared/confirm-dialog';
import { iniciais } from './core/cores';
import { Icon, NomeIcone } from './shared/icon';
import { Logo } from './shared/logo';
import { ToastOutlet } from './shared/toast-outlet';

interface ItemNavegacao {
  rota: string;
  rotulo: string;
  icone: NomeIcone;
}

interface GrupoNavegacao {
  titulo?: string;
  itens: ItemNavegacao[];
}

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon, Logo, ToastOutlet, ConfirmDialog],
  templateUrl: './app.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:keydown.escape)': 'menuAberto.set(false)' },
})
export class App {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly menuAberto = signal(false);

  protected readonly navegacao: readonly GrupoNavegacao[] = [
    {
      itens: [
        { rota: '/', rotulo: 'Visão geral', icone: 'visao-geral' },
        { rota: '/transacoes', rotulo: 'Transações', icone: 'transacoes' },
        { rota: '/metas', rotulo: 'Metas', icone: 'metas' },
      ],
    },
    {
      titulo: 'Cadastros',
      itens: [
        { rota: '/contas', rotulo: 'Contas', icone: 'contas' },
        { rota: '/categorias', rotulo: 'Categorias', icone: 'categorias' },
      ],
    },
  ];

  constructor() {
    this.router.events
      .pipe(
        filter((evento) => evento instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.menuAberto.set(false));
  }

  protected sair(): void {
    this.auth.sair().subscribe(() => this.router.navigate(['/entrar']));
  }

  protected readonly iniciais = iniciais;

  /** "claudio.silva@…" → "Claudio Silva". */
  protected nomeExibicao(email: string): string {
    return email
      .split('@')[0]
      .split(/[._-]+/)
      .filter(Boolean)
      .map((parte) => parte[0].toUpperCase() + parte.slice(1))
      .join(' ');
  }

  protected alternarMenu(): void {
    this.menuAberto.update((aberto) => !aberto);
  }
}
