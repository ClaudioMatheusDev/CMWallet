import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from './auth.service';

/** Telas do app: sem sessão, vai para o login e volta para cá depois de entrar. */
export const autenticadoGuard: CanActivateFn = (_rota, estado) => {
  const router = inject(Router);
  return inject(AuthService)
    .verificarSessao()
    .pipe(
      map((autenticado) =>
        autenticado ? true : router.createUrlTree(['/entrar'], { queryParams: { retorno: estado.url } }),
      ),
    );
};

/** Login e cadastro: quem já está conectado vai direto para o app. */
export const visitanteGuard: CanActivateFn = () => {
  const router = inject(Router);
  return inject(AuthService)
    .verificarSessao()
    .pipe(map((autenticado) => (autenticado ? router.createUrlTree(['/']) : true)));
};

/** Aceita só caminhos internos em `?retorno=`, para o login não servir de redirecionamento aberto. */
export function destinoSeguro(retorno: string | null): string {
  return retorno && retorno.startsWith('/') && !retorno.startsWith('//') ? retorno : '/';
}
