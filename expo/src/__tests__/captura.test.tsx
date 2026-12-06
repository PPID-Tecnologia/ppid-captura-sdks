// `pure`: sem limpeza automática; o afterEach volta aos timers reais antes de desmontar (com timers falsos trava).
import { act, cleanup, render } from '@testing-library/react-native/pure';
import { Appearance, Linking, Platform } from 'react-native';
import type { ShouldStartLoadRequest } from 'react-native-webview/lib/WebViewTypes';
import { PpidCapturaProvider, type ResultadoCaptura, usePpidCaptura } from '..';

// A WebView vira um registro das props que recebeu: o teste aciona os callbacks como o nativo faria.
type PropsWebView = Record<string, unknown> & {
  source: { uri: string };
  onShouldStartLoadWithRequest: (r: Partial<ShouldStartLoadRequest>) => boolean;
};
const mockWebViews: PropsWebView[] = [];
let mockMontagens = 0;
jest.mock('react-native-webview', () => {
  const React = require('react');
  const { View } = require('react-native');
  function WebView(props: PropsWebView) {
    React.useEffect(() => {
      mockMontagens += 1;
    }, []);
    mockWebViews.push(props);
    return React.createElement(View, { testID: 'webview' });
  }
  return { WebView, default: WebView };
});

const URL_CAPTURA = 'https://acme.ppid.app.br/onboarding/liveness#t=segredo';
const ORIGEM = 'https://acme.ppid.app.br';

let abrir: ReturnType<typeof usePpidCaptura>['abrir'];
function Tela() {
  abrir = usePpidCaptura().abrir;
  return null;
}

function ultima(): PropsWebView {
  const p = mockWebViews.at(-1);
  if (!p) throw new Error('nenhuma WebView montada');
  return p;
}

function navegar(url: string, isTopFrame = true): boolean {
  return ultima().onShouldStartLoadWithRequest({ url, isTopFrame, navigationType: 'other' });
}

async function montar() {
  return render(
    <PpidCapturaProvider>
      <Tela />
    </PpidCapturaProvider>,
  );
}

async function abrirCaptura(opcoes?: Parameters<typeof abrir>[1]) {
  let promessa!: Promise<ResultadoCaptura>;
  await act(async () => {
    promessa = abrir(URL_CAPTURA, opcoes);
  });
  // Timers falsos só depois de montar: o render/act do RNTL 14 trava com eles ligados antes do Modal abrir.
  jest.useFakeTimers();
  // Embrulhada: devolver a promessa direto de uma função async faria o await esperar a captura terminar.
  return { promessa };
}

async function avancar(ms: number) {
  await act(async () => {
    jest.advanceTimersByTime(ms);
  });
}

beforeEach(() => {
  jest.clearAllMocks();
  mockWebViews.length = 0;
  mockMontagens = 0;
  jest.spyOn(Appearance, 'getColorScheme').mockReturnValue('light');
  jest.spyOn(Linking, 'openURL').mockResolvedValue(undefined);
});

afterEach(async () => {
  jest.useRealTimers();
  await cleanup();
  jest.restoreAllMocks();
});

it('abre o modal com a URL montada', async () => {
  const tela = await montar();
  await abrirCaptura();
  expect(tela.queryByTestId('webview')).not.toBeNull();
  expect(ultima().source.uri).toBe(`${ORIGEM}/onboarding/liveness#t=segredo&modo=embutido&tema=claro`);
});

it('tela borda a borda: a página resolve a área segura com env(safe-area-inset-*)', async () => {
  const tela = await montar();
  await abrirCaptura();
  const modal = tela.getByTestId('ppid-captura-modal');
  expect(modal.props.statusBarTranslucent).toBe(true);
  expect(modal.props.navigationBarTranslucent).toBe(true);
  // Nada entre o modal e a WebView aplica inset: senão a área segura conta duas vezes (faixa no topo).
  const filhos = tela.getByTestId('ppid-captura-tela');
  expect(filhos.props.style).toEqual({ flex: 1 });
  expect(filhos.props.edges).toBeUndefined();
});

it('props de segurança', async () => {
  await montar();
  await abrirCaptura();
  const p = ultima();
  expect(p.onMessage).toBeUndefined();
  expect(p.injectedJavaScript).toBeUndefined();
  expect(p.injectedJavaScriptBeforeContentLoaded).toBeUndefined();
  expect(p.webviewDebuggingEnabled).toBe(__DEV__);
  expect(p).toMatchObject({
    originWhitelist: ['*'],
    cacheEnabled: false,
    cacheMode: 'LOAD_NO_CACHE',
    setSupportMultipleWindows: false,
    javaScriptCanOpenWindowsAutomatically: false,
    allowFileAccess: false,
    mediaPlaybackRequiresUserAction: false,
    allowsInlineMediaPlayback: true,
    mediaCapturePermissionGrantType: 'grantIfSameHostElsePrompt',
    geolocationEnabled: true,
  });
});

it('incognito só no iOS', async () => {
  jest.replaceProperty(Platform, 'OS', 'ios');
  const ios = await montar();
  await abrirCaptura();
  expect(ultima().incognito).toBe(true);
  await ios.unmount();

  jest.replaceProperty(Platform, 'OS', 'android');
  await montar();
  await abrirCaptura();
  expect(ultima().incognito).toBeFalsy();
});

it('trata o evento fora do callback', async () => {
  const tela = await montar();
  const { promessa } = await abrirCaptura();
  // Fora de act, como o nativo chama: na mesma volta síncrona do callback nada é desmontado.
  expect(navegar(`${ORIGEM}/onboarding/eventos/fechar`)).toBe(false);
  expect(tela.queryByTestId('webview')).not.toBeNull();
  await avancar(0);
  await expect(promessa).resolves.toEqual({ tipo: 'fechada' });
  expect(tela.queryByTestId('webview')).toBeNull();
});

it('concluida fecha sozinha em 2000 ms', async () => {
  const eventos: unknown[] = [];
  const tela = await montar();
  const { promessa } = await abrirCaptura({ aoEvento: (e) => eventos.push(e) });
  navegar(`${ORIGEM}/onboarding/eventos/pronta`);
  navegar(`${ORIGEM}/onboarding/eventos/concluida`);
  await avancar(1999);
  expect(tela.queryByTestId('webview')).not.toBeNull();
  await avancar(1);
  expect(tela.queryByTestId('webview')).toBeNull();
  await expect(promessa).resolves.toEqual({ tipo: 'concluida' });
  expect(eventos).toEqual([{ tipo: 'pronta' }, { tipo: 'concluida' }]);
});

it('encerrada fecha sozinha com o motivo', async () => {
  await montar();
  const { promessa } = await abrirCaptura();
  navegar(`${ORIGEM}/onboarding/eventos/encerrada?motivo=expirado`);
  await avancar(2000);
  await expect(promessa).resolves.toEqual({ tipo: 'encerrada', motivo: 'expirado' });
});

it('fecharNoFim false mantém aberta', async () => {
  const tela = await montar();
  await abrirCaptura({ fecharNoFim: false });
  navegar(`${ORIGEM}/onboarding/eventos/concluida`);
  await avancar(5000);
  expect(tela.queryByTestId('webview')).not.toBeNull();
});

it('erro não fecha e concluida depois vence', async () => {
  const tela = await montar();
  const { promessa } = await abrirCaptura();
  navegar(`${ORIGEM}/onboarding/eventos/erro?codigo=camera_indisponivel`);
  await avancar(5000);
  expect(tela.queryByTestId('webview')).not.toBeNull();
  navegar(`${ORIGEM}/onboarding/eventos/concluida`);
  await avancar(2000);
  await expect(promessa).resolves.toEqual({ tipo: 'concluida' });
});

it('aoEvento que lança não derruba a captura', async () => {
  await montar();
  const { promessa } = await abrirCaptura({
    aoEvento: () => {
      throw new Error('falha do app');
    },
  });
  navegar(`${ORIGEM}/onboarding/eventos/concluida`);
  await avancar(2000);
  await expect(promessa).resolves.toEqual({ tipo: 'concluida' });
});

it('segunda chamada rejeita', async () => {
  await montar();
  let primeira!: Promise<ResultadoCaptura>;
  let segunda!: Promise<unknown>;
  await act(async () => {
    primeira = abrir(URL_CAPTURA);
    segunda = abrir(URL_CAPTURA).catch((e: unknown) => e);
  });
  jest.useFakeTimers();
  expect(await segunda).toEqual(new Error('Já existe uma captura aberta.'));
  expect(mockMontagens).toBe(1);
  navegar(`${ORIGEM}/onboarding/eventos/fechar`);
  await avancar(0);
  await expect(primeira).resolves.toEqual({ tipo: 'fechada' });
});

it('voltar do Android fecha', async () => {
  const tela = await montar();
  const { promessa } = await abrirCaptura();
  const modal = tela.getByTestId('ppid-captura-modal');
  await act(async () => {
    modal.props.onRequestClose();
  });
  await expect(promessa).resolves.toEqual({ tipo: 'fechada' });
});

it('link de outra origem abre no navegador', async () => {
  const tela = await montar();
  await abrirCaptura();
  expect(navegar('https://ppid.com.br/termos?x=1#t=abc')).toBe(false);
  expect(Linking.openURL).toHaveBeenCalledWith('https://ppid.com.br/termos?x=1');
  expect(tela.queryByTestId('webview')).not.toBeNull();
});

it('subquadro de fora não carrega', async () => {
  await montar();
  await abrirCaptura();
  expect(navegar('https://outro.com/frame', false)).toBe(false);
  expect(navegar(`${ORIGEM}/onboarding/x`, false)).toBe(true);
  expect(Linking.openURL).not.toHaveBeenCalled();
});

it('com o filtro real da react-native-webview, só o SDK decide a navegação', async () => {
  // O filtro de origem da biblioteca roda antes do callback e abriria a URL inteira (com o token) no Linking.
  const { createOnShouldStartLoadWithRequest } = jest.requireActual('react-native-webview/lib/WebViewShared');
  jest.spyOn(Linking, 'canOpenURL').mockResolvedValue(true);
  await montar();
  await abrirCaptura();
  const p = ultima();
  const carregar = jest.fn();
  const real = createOnShouldStartLoadWithRequest(carregar, p.originWhitelist, p.onShouldStartLoadWithRequest);
  const evento = (url: string) => ({
    nativeEvent: { url, lockIdentifier: 1, isTopFrame: true, navigationType: 'other' },
  });
  await act(async () => {
    real(evento('https://ppid.com.br/termos?x=1#t=abc'));
    real(evento('intent://scan/#Intent;scheme=zxing;end'));
    real(evento('http://ppid.com.br/termos'));
    await Promise.resolve();
  });
  expect(Linking.openURL).toHaveBeenCalledTimes(1);
  expect(Linking.openURL).toHaveBeenCalledWith('https://ppid.com.br/termos?x=1');
  expect(carregar).toHaveBeenCalledTimes(3);
  for (const [deveCarregar] of carregar.mock.calls) expect(deveCarregar).toBe(false);
});

it('bloqueia esquemas que não são http(s)', async () => {
  await montar();
  await abrirCaptura();
  expect(navegar('intent://scan/#Intent;scheme=zxing;end')).toBe(false);
  expect(navegar('http://ppid.com.br/termos')).toBe(false);
  expect(Linking.openURL).not.toHaveBeenCalled();
});

it('processo da WebView morto recria', async () => {
  await montar();
  await abrirCaptura();
  const uri = ultima().source.uri;
  await act(async () => {
    (ultima().onRenderProcessGone as () => void)();
  });
  expect(mockMontagens).toBe(2);
  await act(async () => {
    (ultima().onContentProcessDidTerminate as () => void)();
  });
  expect(mockMontagens).toBe(3);
  expect(ultima().source.uri).toBe(uri);
});

it('provedor desmontado resolve fechada', async () => {
  const tela = await montar();
  const { promessa } = await abrirCaptura();
  await tela.unmount();
  await expect(promessa).resolves.toEqual({ tipo: 'fechada' });
});

it('URL inválida rejeita sem abrir', async () => {
  const tela = await montar();
  let erro: unknown;
  await act(async () => {
    erro = await abrir('http://acme.ppid.app.br/onboarding/liveness#t=segredo').catch((e: unknown) => e);
  });
  expect(erro).toEqual(new Error('A URL de captura precisa ser https.'));
  expect(tela.queryByTestId('webview')).toBeNull();
});

it('usePpidCaptura fora do provedor lança', async () => {
  jest.spyOn(console, 'error').mockImplementation(() => {});
  await expect(render(<Tela />)).rejects.toThrow('PpidCapturaProvider');
});
