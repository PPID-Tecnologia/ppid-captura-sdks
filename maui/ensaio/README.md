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
2. Compilar e instalar o exemplo (imagem `ppid-captura-maui`, ver `maui/docker`):
   `dotnet build maui/exemplos/Exemplo.Maui -f net9.0-android -p:AndroidSdkDirectory=/opt/android-sdk`
   e instalar o APK com `adb install`.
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

pendente — depende do CAP-01 no ar na hml.
