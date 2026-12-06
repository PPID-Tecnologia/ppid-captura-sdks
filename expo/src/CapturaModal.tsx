import { useState } from 'react';
import { Modal, Platform, StyleSheet, View } from 'react-native';
import { WebView } from 'react-native-webview';

type Props = {
  uri: string;
  /** Devolve se a navegação carrega na WebView. */
  aoNavegar: (url: string, quadroPrincipal: boolean) => boolean;
  aoFechar: () => void;
};

/**
 * Tela cheia com a página de captura. Sem botão nativo: fecha pelo Fechar da página e, no Android, pelo voltar.
 * Sem `onMessage` nem `injectedJavaScript`: a página não fala com o JavaScript do app.
 * Borda a borda, sem área segura do app: a página usa `viewport-fit=cover` e `env(safe-area-inset-*)` (a cor da
 * etapa de luz cobre a tela toda). Uma área segura aqui contaria o inset duas vezes.
 */
export function CapturaModal({ uri, aoNavegar, aoFechar }: Props) {
  // Muda quando o processo da WebView morre: a WebView é recriada com a mesma URL.
  const [geracao, setGeracao] = useState(0);
  const recriar = () => setGeracao((g) => g + 1);

  return (
    <Modal
      testID="ppid-captura-modal"
      visible
      animationType="slide"
      presentationStyle="fullScreen"
      statusBarTranslucent
      navigationBarTranslucent
      onRequestClose={aoFechar}
    >
      <View testID="ppid-captura-tela" style={estilos.tela}>
        <WebView
          key={geracao}
          source={{ uri }}
          // '*': o filtro de origem da biblioteca roda antes do callback e mandaria a URL inteira (com o
          // fragmento) ao Linking. Quem decide é o `aoNavegar` do SDK; nada carrega sem passar por ele.
          originWhitelist={['*']}
          onShouldStartLoadWithRequest={(r) => aoNavegar(r.url, r.isTopFrame !== false)}
          // iOS: armazenamento não persistente da própria WebView. No Android o incognito apagaria os cookies
          // globais do app (CookieManager), então fica desligado; a página não grava nada.
          incognito={Platform.OS === 'ios'}
          webviewDebuggingEnabled={__DEV__}
          cacheEnabled={false}
          cacheMode="LOAD_NO_CACHE"
          setSupportMultipleWindows={false}
          javaScriptCanOpenWindowsAutomatically={false}
          allowFileAccess={false}
          mediaPlaybackRequiresUserAction={false}
          allowsInlineMediaPlayback
          mediaCapturePermissionGrantType="grantIfSameHostElsePrompt"
          geolocationEnabled
          onRenderProcessGone={recriar}
          onContentProcessDidTerminate={recriar}
          style={estilos.tela}
        />
      </View>
    </Modal>
  );
}

const estilos = StyleSheet.create({ tela: { flex: 1 } });
