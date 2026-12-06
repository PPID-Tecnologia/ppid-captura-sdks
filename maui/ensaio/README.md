# Ensaio do SDK Ppid.Captura.Maui no emulador

Roteiro do ensaio do critério 2 (captura embutida). O app é `maui/exemplos/Exemplo.Maui`; o `abrir.mjs` abre a sessão
na sandbox e entrega a `captureUrl` ao app por `adb`, sem imprimir o token.

## Preparo

1. Emulador Android (6 GB) com a câmera traseira apontando para o DroidCam; um dos dois modos de página:
   - hml (preferido): CAP-01 publicado na hml; host `ppid.app.br` (padrão de `HostsPermitidos`).
   - local: `pnpm --filter app-onboarding dev`, com `PermitirHostLocal` (o exemplo liga em Debug). No emulador, use
     `adb reverse tcp:<porta> tcp:<porta>` e `http://localhost:<porta>`: `10.0.2.2` não é contexto seguro e a câmera
     (`getUserMedia`) falha nele.
   Registrar nos resultados qual foi usado.
2. Compilar e instalar o exemplo (imagem `ppid-captura-maui`, ver `maui/docker`). Contra a hml, Release só x86_64:
   `dotnet build maui/exemplos/Exemplo.Maui -c Release -f net9.0-android -p:AndroidSdkDirectory=/opt/android-sdk -p:RuntimeIdentifier=android-x64`
   e instalar `bin/Release/net9.0-android/android-x64/*-Signed.apk` com `adb install`. Para o modo local (Debug),
   acrescentar `-p:EmbedAssembliesIntoApk=true`: sem isso o Debug espera o Fast Deployment e aborta ao abrir
   ("No assemblies found"); o APK Debug com os assemblies passa de 100 MB e pode não caber no emulador. Cada contêiner
   gera uma chave de depuração nova: reinstalar exige `adb uninstall br.com.ppid.captura.exemplo` antes.
3. `cd maui/ensaio && npm install`.
4. Arquivo `.env.e2e` do ppid-sdks (não versionado) com `PPID_SDK_TEST_KEY`; para KYC, também `PPID_KYC_TEMPLATE_ID`
   (chave do produto `kyc` habilitado na sandbox) e, opcionalmente, `PPID_KYC_CPF`, `PPID_KYC_NOME`,
   `PPID_KYC_PRAZO_HORAS`.

SOMENTE ensaio local; app real não liga PermitirHostLocal nem tráfego em texto claro. No exemplo, os dois só valem no
build Debug; o Release não permite host local nem texto claro.

## Abrir

```
node abrir.mjs <caminho do .env.e2e> <caminho do adb> liveness
node abrir.mjs <caminho do .env.e2e> <caminho do adb> kyc
```

Atenção: a `captureUrl` (com o token) passa pelo argv do `adb`, visível na lista de processos da máquina durante o
comando; use só com chaves de sandbox.

O app recebe a URL por intent extra `url` (nunca a exibe) e mostra "URL recebida"; tocar em Liveness ou KYC chama
`PpidCaptura.AbrirAsync`. A tela mostra o `ResultadoCaptura` e a sequência de eventos (sem token). Capturas de tela
ficam nesta pasta e não são versionadas (`*.png` no `.gitignore`).

## Lista de verificação

Liveness:
- [ ] Liveness concluída => `Concluida`; cabeçalho sem PPID.
- [ ] Cancelar pela página => `Encerrada` com `sessao_encerrada`.
- [ ] Voltar do sistema no meio => `Fechada`.
- [ ] Área segura sem sobreposição; na etapa de luz, a cor cobre também as barras do sistema (se não cobrir, a
      `CapturaPage` pinta as barras com a cor da página).

KYC:
- [ ] Fluxo completo (localização, termo, documento pela câmera traseira e por anexo, rosto) => `Concluida`.
- [ ] Anexo pelo seletor do sistema (`content://`, imagens e PDF oferecidos) funciona.
- [ ] Depois de fechar, nenhum arquivo do anexo ficou no cache do app (`adb shell run-as <pacote> ls -R cache`).
- [ ] Link vencido (`PPID_KYC_PRAZO_HORAS` mínimo, ou reabrir depois do prazo) => `Encerrada` com `expirado`.
- [ ] Link para fora do host (ex.: termo) abre no navegador do sistema.

Transversais:
- [ ] `Pronta` aparece no log de eventos do exemplo e a página continua.
- [ ] Depois de `Concluida` a tela fecha sozinha em ~2 s; com `FecharNoFim = false` (chave "Fechar sozinha no fim"
      desligada no exemplo) ela fica aberta.
- [ ] Depois de fechar, o layout do app está normal no Android 15 (borda a borda, target SDK 35).
- [ ] Corrida: botão Fechar da página e voltar do sistema ao mesmo tempo, um único resultado.
- [ ] "Abrir duas vezes" => a segunda chamada falha com `InvalidOperationException`; só uma tela abre.
- [ ] A luz da câmera apaga nos três caminhos de fechar (concluída/encerrada pela página, Fechar, voltar do sistema).
- [ ] `Unloaded` / `Window.Destroying` (fechar o app com a captura aberta) encerra a captura sem vazar a câmera.

## Resultados

05/12/2026 — hml (`ppid.ppid.app.br`, onboarding do #354), emulador Pixel API 37 (16 KB de página, x86_64), Release
x86_64, câmera frontal emulada.

Feito:
- Página embutida: cabeçalho sem marca PPID e com Fechar, área segura sem sobreposição; layout do app normal depois.
- Close da página (antes e com câmera ligada) ⇒ `Fechada`, eventos `Pronta > Fechar`; câmera desconectada.
- Voltar do sistema (antes e com câmera ligada) ⇒ `Fechada`; câmera desconectada.
- Cancelar pela página ⇒ `Encerrada (sessao_encerrada)`, texto final do modo embutido, fecha sozinha.
- Pedido nativo de câmera aparece e a câmera abre no WebView.
- Abrir duas vezes ⇒ uma tela só, sem queda.

Corrigido durante o ensaio:
- Fechar a partir do evento derrubava o app (`PlatformView cannot be null here` em `NavigatingCanceled`): o evento
  agora é tratado fora do `Navigating`.
- A câmera ficava ligada depois de fechar: o WebView nativo nunca era destruído (o `HandlerChanging` não chega com o
  `PlatformView`, e `View.Post` numa view desanexada não roda). Agora o nativo é pego antes do `DisconnectHandler` e
  destruído por post no looper principal.

Pendente:
- Liveness concluída (precisa de rosto real; câmera emulada não passa) e fechamento automático após `Concluida`.
- KYC inteiro, anexo `content://` e cache sem arquivo do anexo: pulados por decisão em 05/12 (sem template `kyc` na conta de sandbox).
- Link vencido, link externo, corrida Fechar+voltar, `Window.Destroying` sem matar o processo.
