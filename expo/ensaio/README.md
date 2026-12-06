# Ensaio do SDK Expo contra a homologação

Roteiro para conferir o `@ppid-tecnologia/captura-expo` num aparelho de verdade (emulador Android e iPhone), com uma
sessão real da sandbox da hml. Não roda no CI.

## Preparo

1. Pacote: em `expo/`, `npm ci && npm run build && npm pack` (gera `ppid-tecnologia-captura-expo-0.1.0.tgz`).
2. Exemplo: em `expo/exemplo/`, `npm install`.
3. Relé: em `expo/ensaio/`, `npm install`. Precisa do `.env.e2e` do `ppid-sdks` (chave de sandbox
   `PPID_SDK_TEST_KEY`; para KYC, `PPID_KYC_TEMPLATE_ID`). Nunca versionar nem imprimir esse arquivo.

## Android (emulador)

A câmera não liga no Expo Go do Android: use o build de desenvolvimento do exemplo.

```sh
adb reverse tcp:8081 tcp:8081
adb reverse tcp:8787 tcp:8787
cd expo/exemplo && npx expo run:android      # instala o app; depois `npx expo start` serve o JavaScript
node ../ensaio/abrir.mjs <caminho>/.env.e2e liveness
```

No app: relé `http://127.0.0.1:8787`, **Abrir**. Cada execução do relé serve uma URL só. No Android 17 o app de
depuração pede "dispositivos próximos" (rede local): sem ela não carrega o JavaScript do Metro.

Build nativo no Windows:

- `TEMP`/`TMP` curtos (por exemplo `D:\gtmp`): com o caminho longo o Gradle falha com `Unable to establish loopback
  connection`.
- `ANDROID_HOME` sem espaço no caminho (uma junção, `New-Item -ItemType Junction`): com espaço o CMake chama o
  `clang++` pelo nome curto e o link falha por falta da libc++.
- Projeto num caminho curto e, por causa do `react-native-safe-area-context` do exemplo, o CMake 4.x no módulo
  `app` (`android { externalNativeBuild { cmake { version "4.1.2" } } }` no `android/app/build.gradle` gerado): o
  ninja do CMake 3.22 não aceita caminho com mais de 260 caracteres.
- Depois de trocar o pacote em `node_modules`, `npx expo start --clear`: o Metro guarda o código antigo.

## iPhone

Expo Go da App Store (mesma versão do Expo SDK do exemplo) ou build de desenvolvimento. Máquina e iPhone na mesma
rede; relé `http://<ip-da-máquina>:8787` (o relé imprime os IPs).

## Lista de verificação

- [ ] Liveness abre embutida, cabeçalho da página com Fechar, área segura respeitada.
- [ ] Câmera frontal liga; detector roda; desafios aparecem.
- [ ] Etapa de luz cobre a tela toda.
- [ ] Fechar da página ⇒ resultado `fechada`, sem queda do app.
- [ ] Voltar do Android ⇒ `fechada`.
- [ ] Cancelar na página ⇒ `encerrada` e a tela fecha sozinha em 2 s.
- [ ] Câmera apaga ao fechar (Android: `adb shell dumpsys media.camera` sem cliente aberto).
- [ ] Link de outro site abre no navegador do sistema.
- [ ] **Abrir duas vezes** ⇒ uma recusada, uma tela só.
- [ ] Liveness concluída com rosto real ⇒ `concluida` e fecha em 2 s.
- [ ] KYC completo (quando houver template na sandbox).

## Resultados

06/12/2026, emulador Android (Pixel, API 37, câmera frontal emulada), build de desenvolvimento do exemplo, Expo SDK 58,
sessão de Liveness da sandbox da hml:

- [x] Abre embutida, cabeçalho da página com Fechar, área segura respeitada (a página vai de borda a borda; antes da
      correção o SDK somava a área segura do app à da página e sobrava uma faixa no topo).
- [x] Câmera liga (pedido de permissão do Android vindo da página); detector roda.
- [x] Fechar da página ⇒ `fechada`. Voltar do Android ⇒ `fechada`.
- [x] Cancelar na página ⇒ evento `encerrada` (`sessao_encerrada`) e a tela fecha sozinha em 2 s.
- [x] Câmera apaga ao fechar (`dumpsys media.camera` sem cliente).
- [x] **Abrir duas vezes** ⇒ uma recusada ("Já existe uma captura aberta."), uma tela só.
- [ ] Etapa de luz, Liveness concluída com rosto real, link externo, KYC: pendentes (pedem rosto/aparelho real).
- Expo Go no Android: a página abre e fecha, mas a câmera fica em "Abrindo a câmera…" (`getUserMedia` não responde
  mesmo com a permissão concedida). Limite do Expo Go; o README do SDK manda usar build próprio.

06/12/2026, iPhone (iOS, Dynamic Island), Expo Go com login (o Expo Go exige conta Expo no aparelho e `npx expo login`
na máquina), Expo SDK 58, sessões de Liveness da sandbox da hml:

- [x] Abre embutida, cabeçalho da página com Fechar abaixo da barra de status, botão Começar acima da barra inferior.
- [x] Câmera frontal liga (pedido do iOS vindo da página); detector roda; desafios aparecem.
- [x] Etapa de luz cobre a tela toda, inclusive em volta da Dynamic Island.
- [x] Liveness concluída com rosto real ⇒ `concluida` e fecha em 2 s (três vezes).
- [x] Fechar da página ⇒ `fechada`, sem queda do app.
- [x] **Abrir duas vezes** ⇒ uma recusada ("Já existe uma captura aberta."), uma tela só.
- [x] Cancelar na página ⇒ evento `encerrada` (`sessao_encerrada`) e a tela fecha sozinha em 2 s.
- Link externo: a página de Liveness não tem link de outro site; coberto pelo teste com o filtro real da
  `react-native-webview` ("só o SDK decide a navegação").
