import { type EventoCaptura, PREFIXO_EVENTOS } from './tipos';

/** Destino de uma navegação do quadro principal. */
export type Destino = 'carregar' | 'evento' | 'externo' | 'bloquear';

function analisar(alvo: string): URL | null {
  try {
    return new URL(alvo);
  } catch {
    return null;
  }
}

/**
 * Mesma origem da captura ⇒ `carregar` (ou `evento` no caminho sentinela); https de outra origem ⇒ `externo`
 * (abre no navegador do sistema); o resto ⇒ `bloquear`.
 */
export function classificar(captura: URL, alvo: string): Destino {
  const url = analisar(alvo);
  if (!url || (url.protocol !== 'https:' && url.protocol !== 'http:')) return 'bloquear';
  if (url.origin === captura.origin) return url.pathname.startsWith(PREFIXO_EVENTOS) ? 'evento' : 'carregar';
  return url.protocol === 'https:' ? 'externo' : 'bloquear';
}

function parametro(url: URL, nome: string): string | undefined {
  const valor = url.searchParams.get(nome);
  return valor ? valor : undefined;
}

/** Lê o evento do caminho sentinela; nome desconhecido ⇒ `null`. O evento nunca carrega a URL. */
export function lerEvento(alvo: string): EventoCaptura | null {
  const url = analisar(alvo);
  if (!url?.pathname.startsWith(PREFIXO_EVENTOS)) return null;
  const nome = url.pathname.slice(PREFIXO_EVENTOS.length);
  switch (nome) {
    case 'pronta':
    case 'concluida':
    case 'fechar':
      return { tipo: nome };
    case 'encerrada': {
      const motivo = parametro(url, 'motivo');
      return motivo ? { tipo: 'encerrada', motivo } : { tipo: 'encerrada' };
    }
    case 'erro': {
      const codigo = parametro(url, 'codigo');
      return codigo ? { tipo: 'erro', codigo } : { tipo: 'erro' };
    }
    default:
      return null;
  }
}

/** Tira o fragmento (pode ter o token) antes de mandar a URL ao navegador do sistema. */
export function semFragmento(alvo: string): string {
  const i = alvo.indexOf('#');
  return i < 0 ? alvo : alvo.slice(0, i);
}
