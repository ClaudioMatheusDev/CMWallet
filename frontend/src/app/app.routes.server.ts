import { RenderMode, ServerRoute } from '@angular/ssr';

/**
 * As telas mostram dados do usuário carregados da API, sem necessidade de SEO: a renderização fica
 * no navegador. O servidor Node serve os arquivos estáticos e encaminha `/api` (veja `server.ts`).
 */
export const serverRoutes: ServerRoute[] = [
  {
    path: '**',
    renderMode: RenderMode.Client,
  }
];
