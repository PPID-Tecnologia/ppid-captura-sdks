import { createContext, type ReactNode, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { Appearance, Linking } from 'react-native';
import { CapturaModal } from './CapturaModal';
import { AcumuladorDeResultado } from './nucleo/acumulador';
import { classificar, lerEvento, semFragmento } from './nucleo/navegacao';
import {
  ATRASO_FECHAMENTO_FINAL_MS,
  type EventoCaptura,
  type OpcoesCaptura,
  type ResultadoCaptura,
} from './nucleo/tipos';
import { montarUrl, validarUrl } from './nucleo/url';

/** Captura aberta: só na memória do provedor (a URL tem o token). */
type Captura = {
  captura: URL;
  uri: string;
  opcoes: OpcoesCaptura;
  acumulador: AcumuladorDeResultado;
  resolver: (r: ResultadoCaptura) => void;
  temporizador?: ReturnType<typeof setTimeout>;
};

type ContextoCaptura = {
  abrir: (captureUrl: string, opcoes?: OpcoesCaptura) => Promise<ResultadoCaptura>;
};

const Contexto = createContext<ContextoCaptura | null>(null);

/** Coloque na raiz do app: renderiza a tela da captura por cima de tudo quando `abrir` é chamado. */
export function PpidCapturaProvider({ children }: { children: ReactNode }) {
  const ativaRef = useRef<Captura | null>(null);
  const [ativa, setAtiva] = useState<Captura | null>(null);

  const encerrar = useCallback((alvo: Captura) => {
    if (ativaRef.current !== alvo) return;
    if (alvo.temporizador) clearTimeout(alvo.temporizador);
    ativaRef.current = null;
    setAtiva(null);
    alvo.resolver(alvo.acumulador.resultado);
  }, []);

  const tratarEvento = useCallback(
    (alvo: Captura, evento: EventoCaptura) => {
      if (ativaRef.current !== alvo) return;
      try {
        alvo.opcoes.aoEvento?.(evento);
      } catch {
        // Erro do app no callback não pode deixar a câmera ligada nem a promessa pendente.
      }
      if (evento.tipo === 'fechar') {
        encerrar(alvo);
        return;
      }
      const pedeFechamento = alvo.acumulador.registrar(evento);
      if (pedeFechamento && alvo.opcoes.fecharNoFim !== false && !alvo.temporizador) {
        alvo.temporizador = setTimeout(() => encerrar(alvo), ATRASO_FECHAMENTO_FINAL_MS);
      }
    },
    [encerrar],
  );

  const abrir = useCallback((captureUrl: string, opcoes: OpcoesCaptura = {}) => {
    if (ativaRef.current) return Promise.reject(new Error('Já existe uma captura aberta.'));
    let captura: URL;
    let uri: string;
    try {
      captura = validarUrl(captureUrl, opcoes);
      uri = montarUrl(captura, opcoes, Appearance.getColorScheme() === 'dark');
    } catch (e) {
      return Promise.reject(e);
    }
    return new Promise<ResultadoCaptura>((resolver) => {
      const nova: Captura = { captura, uri, opcoes, acumulador: new AcumuladorDeResultado(), resolver };
      ativaRef.current = nova;
      setAtiva(nova);
    });
  }, []);

  // App desmontou o provedor com a captura aberta: a WebView sai junto e a promessa não fica pendente.
  useEffect(
    () => () => {
      const alvo = ativaRef.current;
      if (alvo) encerrar(alvo);
    },
    [encerrar],
  );

  const aoNavegar = useCallback(
    (alvo: Captura, url: string, quadroPrincipal: boolean): boolean => {
      const destino = classificar(alvo.captura, url);
      if (!quadroPrincipal) return destino === 'carregar';
      switch (destino) {
        case 'carregar':
          return true;
        case 'evento': {
          const evento = lerEvento(url);
          // Fora do callback de navegação: fechar dentro dele derrubava o app no MAUI.
          if (evento) setTimeout(() => tratarEvento(alvo, evento), 0);
          return false;
        }
        case 'externo':
          // Sem o fragmento: um link de fora nunca leva o token ao navegador.
          Linking.openURL(semFragmento(url)).catch(() => {});
          return false;
        default:
          return false;
      }
    },
    [tratarEvento],
  );

  const valor = useMemo(() => ({ abrir }), [abrir]);
  return (
    <Contexto.Provider value={valor}>
      {children}
      {ativa && (
        <CapturaModal
          uri={ativa.uri}
          origem={ativa.captura.origin}
          aoNavegar={(url, quadroPrincipal) => aoNavegar(ativa, url, quadroPrincipal)}
          aoFechar={() => encerrar(ativa)}
        />
      )}
    </Contexto.Provider>
  );
}

/** Abre a captura embutida. Uma por vez: a segunda chamada com uma aberta rejeita. */
export function usePpidCaptura(): ContextoCaptura {
  const contexto = useContext(Contexto);
  if (!contexto) throw new Error('usePpidCaptura precisa estar dentro de <PpidCapturaProvider>.');
  return contexto;
}
