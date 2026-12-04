import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

/**
 * Se a sessão expirar durante o uso, a API responde 401: o app esquece o usuário e leva ao login,
 * guardando a tela atual para voltar depois. As rotas de autenticação tratam o próprio 401.
 */
export const sessaoInterceptor: HttpInterceptorFn = (requisicao, proximo) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return proximo(requisicao).pipe(
    catchError((erro: unknown) => {
      if (erro instanceof HttpErrorResponse && erro.status === 401 && !requisicao.url.includes('/auth/')) {
        auth.encerrarLocalmente();
        const atual = router.url;
        if (!atual.startsWith('/entrar')) {
          router.navigate(['/entrar'], { queryParams: { retorno: atual } });
        }
      }
      return throwError(() => erro);
    }),
  );
};
