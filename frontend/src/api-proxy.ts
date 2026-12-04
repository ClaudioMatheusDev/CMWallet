import type { RequestHandler } from 'express';
import { request as requestHttp } from 'node:http';
import { request as requestHttps } from 'node:https';

/**
 * Encaminha as chamadas a `/api` para a API .NET. O navegador fala só com este servidor
 * (mesma origem), então não é preciso CORS nem embutir a URL da API no build.
 * Em desenvolvimento, quem faz esse papel é o `proxy.conf.json` do `ng serve`.
 */
export function proxyDaApi(alvo: string): RequestHandler {
  const destino = new URL(alvo);
  const enviar = destino.protocol === 'https:' ? requestHttps : requestHttp;
  const prefixo = destino.pathname.replace(/\/$/, '');

  return (req, res) => {
    const repasse = enviar(
      {
        protocol: destino.protocol,
        hostname: destino.hostname,
        port: destino.port,
        method: req.method,
        // `originalUrl` mantém o prefixo /api que o `app.use('/api', …)` remove de `req.url`.
        path: prefixo + req.originalUrl,
        headers: {
          ...req.headers,
          host: destino.host,
          'x-forwarded-host': req.headers.host ?? '',
          'x-forwarded-proto': req.protocol,
          'x-forwarded-for': req.ip ?? '',
        },
      },
      (resposta) => {
        res.writeHead(resposta.statusCode ?? 502, resposta.headers);
        resposta.pipe(res);
      },
    );

    repasse.on('error', (erro) => {
      console.error(`Falha ao encaminhar ${req.method} ${req.originalUrl} para a API:`, erro.message);
      if (res.headersSent) {
        res.destroy(erro);
        return;
      }
      res.status(502).type('application/problem+json').json({
        status: 502,
        title: 'API indisponível',
        detail: 'Não foi possível conectar ao servidor. Tente novamente em instantes.',
      });
    });

    req.pipe(repasse);
  };
}
