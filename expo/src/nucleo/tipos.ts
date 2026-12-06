/** Idiomas aceitos pela página de captura. */
export type Idioma = 'pt-BR' | 'en' | 'es';

/** Tema da página: `sistema` segue o esquema de cores do aparelho. */
export type Tema = 'claro' | 'escuro' | 'sistema';

/** Evento que a página emite pela navegação para `/onboarding/eventos/<evento>`. */
export type EventoCaptura =
  | { tipo: 'pronta' | 'concluida' | 'fechar' }
  | { tipo: 'encerrada'; motivo?: string }
  | { tipo: 'erro'; codigo?: string };

/**
 * Resultado final da captura. `concluida` é definitivo; fora ele vale o último `encerrada`/`erro`; sem evento final,
 * `fechada`. Nunca traz a URL nem o token.
 */
export type ResultadoCaptura =
  | { tipo: 'concluida' }
  | { tipo: 'encerrada'; motivo?: string }
  | { tipo: 'erro'; codigo?: string }
  | { tipo: 'fechada' };

export type OpcoesCaptura = {
  /** Idioma da página; omitido, a página escolhe. */
  idioma?: Idioma;
  /** Tema da página (padrão `sistema`). */
  tema?: Tema;
  /** Hosts aceitos (o host ou um subdomínio dele). Padrão: `["ppid.app.br"]`. */
  hostsPermitidos?: string[];
  /** SOMENTE ensaio local: aceita localhost, 127.0.0.1, 10.0.2.2, ::1 e *.localhost, em http ou https. */
  permitirHostLocal?: boolean;
  /** Fecha sozinha 2 s depois de `concluida`/`encerrada` (padrão `true`). */
  fecharNoFim?: boolean;
  /** Recebe cada evento da página, na ordem. */
  aoEvento?: (evento: EventoCaptura) => void;
};

/** Atraso entre `concluida`/`encerrada` e o fechamento automático. */
export const ATRASO_FECHAMENTO_FINAL_MS = 2000;

export const HOSTS_PADRAO: readonly string[] = ['ppid.app.br'];

export const PREFIXO_CAMINHO = '/onboarding/';

export const PREFIXO_EVENTOS = '/onboarding/eventos/';
