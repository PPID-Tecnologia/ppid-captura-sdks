# @ppid-tecnologia/captura-expo

Abre a captura da PPID (Liveness avulsa, Liveness passiva e KYC) **dentro** do seu app Expo ou React Native, numa tela própria, sem
redirecionar para o navegador. Android e iOS. Só JavaScript sobre
[`react-native-webview`](https://github.com/react-native-webview/react-native-webview): sem código nativo próprio.

O fluxo é o mesmo do SDK MAUI (`Ppid.Captura.Maui`):

1. O **backend** do seu app cria a sessão de Liveness, a operação de Liveness passiva (`POST /v1/liveness-passiva`) ou
   o caso KYC na API da PPID (com a chave, que nunca vai para o aparelho) e devolve ao app só a `captureUrl`. Veja a
   tabela de produtos no [README do repositório](../README.md#produtos).
2. O app chama `abrir(captureUrl)`. A tela da captura cobre o app, a pessoa faz a verificação e a tela fecha.
3. `abrir` devolve o resultado final. O resultado oficial (aprovado, reprovado) o backend lê na API ou no webhook.

## Instalação

```sh
npx expo install @ppid-tecnologia/captura-expo react-native-webview
```

React Native sem Expo: `npm install` dos dois pacotes e `pod install` em `ios/`.

Versões testadas (emulador Android e iPhone pelo Expo Go): Expo SDK 58, React Native 0.88, `react-native-webview` 14.0.

**Android: use um build de desenvolvimento ou de produção (`npx expo run:android`, EAS), não o Expo Go.** No Expo Go
a página abre, mas a câmera não liga. No build do próprio app o Android pede a permissão da câmera quando a página
precisa.

## Uso

```tsx
import { PpidCapturaProvider, usePpidCaptura } from '@ppid-tecnologia/captura-expo';

export default function App() {
  return (
    <PpidCapturaProvider>
      <Rotas />
    </PpidCapturaProvider>
  );
}

function BotaoVerificar() {
  const { abrir } = usePpidCaptura();
  async function verificar() {
    const { captureUrl } = await meuBackend.criarSessaoLiveness();
    const resultado = await abrir(captureUrl, { idioma: 'pt-BR' });
    if (resultado.tipo === 'concluida') await meuBackend.consultarResultado();
  }
  return <Button title="Verificar" onPress={verificar} />;
}
```

### Resultado

| `tipo` | Quando |
| --- | --- |
| `concluida` | A pessoa terminou a captura. Definitivo: nada depois muda. |
| `encerrada` | A página encerrou sem concluir. `motivo`: `sessao_encerrada`, `expirado`, `substituido`, `concluido`, `prazo_encerrado` ou `invalido`. |
| `erro` | A página relatou um erro; a tela continua aberta. `codigo`: `camera_indisponivel`, `token_ausente` ou `falha`. |
| `fechada` | A tela fechou sem evento final (Fechar da página, voltar do Android, app desmontou o provedor). |

Entre `encerrada` e `erro` vale o último; `concluida` não é sobrescrita.

### Opções

| Opção | Padrão | |
| --- | --- | --- |
| `idioma` | a página escolhe | `'pt-BR'`, `'en'` ou `'es'`. |
| `tema` | `'sistema'` | `'claro'`, `'escuro'` ou `'sistema'` (segue o aparelho). |
| `fecharNoFim` | `true` | Fecha sozinha 2 s depois de `concluida`/`encerrada`. |
| `aoEvento` | — | Recebe `pronta`, `concluida`, `encerrada`, `erro` e `fechar`, na ordem. |
| `hostsPermitidos` | `['ppid.app.br']` | Hosts aceitos (o host ou subdomínio). |
| `permitirHostLocal` | `false` | **Só ensaio local**: aceita `localhost`, `127.0.0.1`, `10.0.2.2`, `::1` e `*.localhost`. |

Uma captura por vez: chamar `abrir` com outra aberta rejeita. `abrir` também rejeita, sem abrir nada, se a URL não for
https, tiver porta, credenciais, host fora da lista, caminho fora de `/onboarding/` ou não tiver exatamente um token.
(O SDK MAUI não confere o caminho; este confere.)

## Permissões

O app declara as permissões; o pedido em tempo de execução acontece quando a página precisa (câmera ao começar,
localização só se o template pedir).

Expo (`app.json`):

```json
{
  "expo": {
    "ios": {
      "infoPlist": {
        "NSCameraUsageDescription": "A câmera é usada na verificação facial.",
        "NSLocationWhenInUseUsageDescription": "A localização pode ser pedida na verificação.",
        "NSPhotoLibraryUsageDescription": "Para anexar a foto de um documento."
      }
    },
    "android": {
      "permissions": [
        "android.permission.CAMERA",
        "android.permission.ACCESS_FINE_LOCATION",
        "android.permission.ACCESS_COARSE_LOCATION"
      ]
    }
  }
}
```

React Native sem Expo: as mesmas chaves no `ios/<App>/Info.plist` e, no `android/app/src/main/AndroidManifest.xml`,
`<uses-permission android:name="android.permission.CAMERA" />` e as duas de localização.

## Segurança

- A página não fala com o JavaScript do app: sem `onMessage`, sem `injectedJavaScript`. Os eventos chegam pela navegação
  para `/onboarding/eventos/<evento>`, que o SDK cancela e lê.
- Toda navegação passa pelo SDK (o filtro de origem da biblioteca fica aberto, `originWhitelist={['*']}`, porque ele
  mandaria a URL inteira ao `Linking`). Só a origem da captura carrega; link https de outro site abre no navegador do
  sistema, sem o fragmento (onde fica o token); outros esquemas (`intent:`, `file:`, `javascript:`…) são bloqueados.
- Host e caminho da `captureUrl` são conferidos sem confiar no `URL` global (no React Native sem Expo ele é um
  polyfill que não normaliza): host só com letras, dígitos, `-` e `.`; caminho sem `..` nem `\`.
- O token fica só na memória do componente: não vai para log, estado persistido nem resultado.
- Depuração da WebView só em `__DEV__`.
- iOS: armazenamento não persistente (`incognito`). Android: o `incognito` apagaria os cookies globais do app, então fica
  desligado; a página não grava nada no aparelho.
- Ao fechar, a WebView é desmontada e a câmera apaga.

## Limites

- Android: o `onShouldStartLoadWithRequest` não vê navegação de subquadros. A página não tem iframes e responde
  `X-Frame-Options: DENY`.
- Android: a biblioteca espera a resposta do JavaScript por até 250 ms para decidir uma navegação; com o JavaScript do
  app ocupado além disso, a navegação segue sem o SDK (o evento chega atrasado ou um link de fora carrega na tela).
  Mantenha o JavaScript livre enquanto a captura está aberta.
- iOS: a tela é cheia (`fullScreen`), sem o gesto de arrastar para fechar: fecha pelo Fechar da página.
- A tela vai de borda a borda; a própria página respeita a área segura (`env(safe-area-inset-*)`). WebView do Android
  antiga, sem esse suporte, deixa o cabeçalho sob a barra de status.
- Android no Expo Go: a câmera não liga (ver Instalação).
- Web (React Native Web) não é suportado.

## Licença

Apache-2.0.
