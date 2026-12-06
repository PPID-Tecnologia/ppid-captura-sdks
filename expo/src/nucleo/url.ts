import { HOSTS_PADRAO, type OpcoesCaptura, PREFIXO_CAMINHO } from './tipos';

const IDIOMAS = ['pt-BR', 'en', 'es'];
const HOSTS_LOCAIS = ['localhost', '127.0.0.1', '10.0.2.2', '[::1]'];

// O `URL` do React Native sem Expo é um polyfill por regex: não normaliza host nem caminho. Por isso host e caminho são
// conferidos aqui, sem confiar no parser: um `\` ou `%5C` no host faria a WebView (WHATWG) carregar outro site.
const HOSTNAME_VALIDO = /^[a-z0-9-]+(\.[a-z0-9-]+)*$/;
const SEGMENTO_DE_PONTOS = /^(\.|%2e){1,2}$/i;

function hostnameValido(hostname: string): boolean {
  return HOSTNAME_VALIDO.test(hostname);
}

function caminhoValido(pathname: string): boolean {
  return (
    pathname.startsWith(PREFIXO_CAMINHO) &&
    !pathname.includes('\\') &&
    !pathname.split('/').some((s) => SEGMENTO_DE_PONTOS.test(s))
  );
}

function temEspacoOuControle(texto: string): boolean {
  for (const c of texto) {
    const codigo = c.charCodeAt(0);
    if (codigo <= 0x20 || codigo === 0x7f || /\s/.test(c)) return true;
  }
  return false;
}

function hostLocal(hostname: string): boolean {
  return HOSTS_LOCAIS.includes(hostname) || (hostnameValido(hostname) && hostname.endsWith('.localhost'));
}

function hostPermitido(hostname: string, hosts: readonly string[]): boolean {
  return hosts.some((h) => {
    const permitido = h.toLowerCase();
    return hostname === permitido || hostname.endsWith(`.${permitido}`);
  });
}

/** Lê o token cru do fragmento (sem decodificar). Lança se não houver exatamente um `t` não vazio. */
function lerToken(fragmento: string): string {
  const tokens = fragmento
    .replace(/^#/, '')
    .split('&')
    .filter((p) => p === 't' || p.startsWith('t='))
    .map((p) => p.slice(2));
  const [token] = tokens;
  if (tokens.length !== 1 || !token) throw new Error('A URL de captura precisa de um único token não vazio.');
  return token;
}

/**
 * Valida a `captureUrl` recebida do backend antes de abrir. As mensagens de erro nunca trazem a URL (tem o token).
 */
export function validarUrl(captureUrl: string, opcoes: OpcoesCaptura): URL {
  if (opcoes.idioma !== undefined && !IDIOMAS.includes(opcoes.idioma)) {
    throw new Error('Idioma inválido: use pt-BR, en ou es.');
  }
  let url: URL;
  try {
    if (typeof captureUrl !== 'string' || temEspacoOuControle(captureUrl)) throw new TypeError();
    url = new URL(captureUrl);
  } catch {
    throw new Error('A URL de captura precisa ser absoluta.');
  }
  if (url.username || url.password) throw new Error('A URL de captura não pode ter credenciais.');

  const local = opcoes.permitirHostLocal === true && hostLocal(url.hostname);
  if (local) {
    if (url.protocol !== 'http:' && url.protocol !== 'https:') throw new Error('A URL de captura precisa ser https.');
  } else {
    if (url.protocol !== 'https:') throw new Error('A URL de captura precisa ser https.');
    if (url.port !== '') throw new Error('A URL de captura não pode ter porta.');
    if (!hostnameValido(url.hostname) || !hostPermitido(url.hostname, opcoes.hostsPermitidos ?? HOSTS_PADRAO)) {
      throw new Error('O host da URL de captura não está nos hosts permitidos.');
    }
  }
  if (!caminhoValido(url.pathname)) throw new Error('O caminho da URL de captura não é /onboarding/.');
  lerToken(url.hash);
  return url;
}

/**
 * Monta a URL que a WebView abre: origem, caminho e query como vieram; fragmento só com o token (intacto),
 * `modo=embutido`, `lang` (se houver) e `tema`.
 */
export function montarUrl(captura: URL, opcoes: OpcoesCaptura, temaEscuroDoSistema: boolean): string {
  const token = lerToken(captura.hash);
  const tema = opcoes.tema ?? 'sistema';
  const escuro = tema === 'escuro' || (tema === 'sistema' && temaEscuroDoSistema);
  const partes = [`t=${token}`, 'modo=embutido'];
  if (opcoes.idioma) partes.push(`lang=${opcoes.idioma}`);
  partes.push(`tema=${escuro ? 'escuro' : 'claro'}`);
  return `${captura.origin}${captura.pathname}${captura.search}#${partes.join('&')}`;
}
