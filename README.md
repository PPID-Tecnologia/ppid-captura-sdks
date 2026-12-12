# ppid-captura-sdks

SDKs de captura embutida da PPID: hospedam a página de captura da PPID (onboarding/KYC) dentro do app do cliente,
em um WebView, e devolvem o resultado ao app por eventos.

| Plataforma | Pasta | Estado |
| --- | --- | --- |
| .NET MAUI (Android) | [maui/](maui/) | 0.1.0 (NuGet: `Ppid.Captura.Maui`) |
| Expo / React Native (Android e iOS) | [expo/](expo/) | 0.1.0 (npm: `@ppid-tecnologia/captura-expo`) |

O desenho da captura embutida (página hospedada, fragmento, eventos) está no resumo de design do repositório da plataforma PPID (repositório privado da PPID).

## Produtos

A integração é a mesma para todos: o backend cria a operação na API da PPID, recebe a `captureUrl` e a entrega ao
app, que a abre com o SDK. Nenhum produto exige versão nova do SDK.

| Produto | Criação no backend | Página aberta | Resultado no backend |
| --- | --- | --- | --- |
| Liveness avulsa | sessão de Liveness | `/onboarding/liveness` | leitura da sessão ou webhook |
| Liveness passiva | `POST /v1/liveness-passiva` | `/onboarding/liveness-passiva` | `GET /v1/liveness-passiva/{id}` ou webhook `liveness_passiva.concluida.v1` |
| KYC | caso KYC | `/onboarding/kyc` | leitura do caso ou webhook |

Na **Liveness passiva**, a criação devolve também o `uploadToken`, para quem envia a foto pelo próprio backend. Pela
`captureUrl`, a página guia o rosto da pessoa, captura as imagens e as envia sozinha; o app não manda foto nenhuma. A
`captureUrl` só vale no endereço da empresa (`<empresa>.ppid.app.br`), dentro do prazo `expiraEm` da operação.

Com os SDKs de servidor da PPID (`@ppid-tecnologia/sdk`, `Ppid.Sdk`, Java, PHP e Go, versão 0.2.0):

- **Liveness avulsa**: `liveness.abrirSessao` devolve a `captureUrl`.
- **Liveness passiva**: a criação pelo SDK devolve só o `uploadToken`, sem a `captureUrl`. Para abrir a página pelo
  app, crie a operação por HTTP (`POST /v1/liveness-passiva`) e use o SDK para ler o resultado.
- **KYC**: não há atalho. Crie o caso pelo cliente gerado do SDK (`api`) ou por HTTP (`POST /v1/kyc/casos`); a
  resposta traz o `link`, que é a URL a abrir no app.

## Como funciona

1. O backend do cliente cria o link de captura pela API da PPID e entrega o `captureUrl` ao app.
2. O SDK valida o endereço (HTTPS, host da lista permitida, sem `userinfo`, com `#t=` no fragmento) e abre a página
   com `#t=<token>&modo=embutido&lang=…&tema=…`. O token fica só no fragmento: nunca vai na query nem em log.
3. A página avisa o app navegando para `/onboarding/eventos/<evento>` no mesmo host (`pronta`, `concluida`,
   `encerrada?motivo=`, `erro?codigo=`, `fechar`). O SDK intercepta essas navegações e as converte em eventos.
4. Qualquer outro endereço fora do host da captura é aberto no navegador do aparelho ou bloqueado
   (`javascript:`, `intent:`, `file:`).

No Expo, `usePpidCaptura().abrir` também abre uma por vez (a segunda rejeita). No MAUI, `PpidCaptura.AbrirAsync` abre uma captura por vez: outra chamada enquanto uma está aberta falha com
`InvalidOperationException` (a limpeza de cache e cookies do WebView vale para o processo inteiro).

## Núcleo sem MAUI

A lógica de URL, hosts e eventos fica em `maui/src/Ppid.Captura.Maui/Nucleo` e não depende de MAUI nem de Android,
de modo que é testada em um projeto `net10.0` comum:

```
dotnet test maui/tests/Ppid.Captura.Maui.Testes
```

## Compilar o SDK MAUI

A biblioteca (`net9.0-android` e `net10.0-android`) compila num contêiner com o .NET 10, o workload `maui-android` e
o Android SDK (plataformas 35 e 36), sem instalar nada na máquina:

```
docker build -t ppid-captura-maui maui/docker
docker run --rm -v "$PWD":/w -w /w ppid-captura-maui dotnet build maui/Ppid.Captura.Maui.sln -c Release -p:AndroidSdkDirectory=/opt/android-sdk
docker run --rm -v "$PWD":/w -w /w ppid-captura-maui dotnet test maui/tests/Ppid.Captura.Maui.Testes
```

## Lançamento

Veja [RELEASING.md](RELEASING.md).

## Licença

Apache-2.0. Veja [LICENSE](LICENSE).
