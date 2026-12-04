import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Observable, finalize } from 'rxjs';
import { AuthService, Usuario } from '../../core/auth/auth.service';
import { destinoSeguro } from '../../core/auth/guards';
import { mensagemDeErro } from '../../core/http-error';
import { Icon } from '../../shared/icon';
import { Logo } from '../../shared/logo';

export type ModoAcesso = 'entrar' | 'cadastro';

/** Login e cadastro: a mesma tela, com o modo vindo da rota (`data.modo`). */
@Component({
  selector: 'app-acesso-page',
  imports: [ReactiveFormsModule, RouterLink, Icon, Logo],
  host: { class: 'auth-page' },
  templateUrl: './acesso-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AcessoPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly modo = signal<ModoAcesso>(this.route.snapshot.data['modo'] ?? 'entrar');
  protected readonly cadastro = computed(() => this.modo() === 'cadastro');
  private readonly retorno = destinoSeguro(this.route.snapshot.queryParamMap.get('retorno'));

  protected readonly ano = new Date().getFullYear();
  protected readonly enviando = signal(false);
  protected readonly enviado = signal(false);
  protected readonly erro = signal<string | null>(null);

  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
    senha: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(128)]],
    lembrar: [true],
  });

  protected invalido(campo: 'email' | 'senha'): boolean {
    const controle = this.form.controls[campo];
    return controle.invalid && (controle.touched || this.enviado());
  }

  protected enviar(): void {
    this.enviado.set(true);
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { email, senha, lembrar } = this.form.getRawValue();
    const requisicao: Observable<Usuario> = this.cadastro()
      ? this.auth.cadastrar(email.trim(), senha)
      : this.auth.entrar(email.trim(), senha, lembrar);

    this.enviando.set(true);
    this.erro.set(null);
    requisicao.pipe(finalize(() => this.enviando.set(false))).subscribe({
      next: () => this.router.navigateByUrl(this.retorno),
      error: (erro: unknown) =>
        this.erro.set(
          mensagemDeErro(
            erro,
            this.cadastro() ? 'Não foi possível criar a conta.' : 'Não foi possível entrar.',
          ),
        ),
    });
  }
}
