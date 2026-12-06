# ppid-captura-sdks

SDKs de captura embutida da PPID: hospedam a página de captura da PPID (onboarding/KYC) dentro do app do cliente,
em um WebView, e devolvem o resultado ao app por eventos.

| Plataforma | Pasta | Estado |
| --- | --- | --- |
| .NET MAUI (Android) | [maui/](maui/) | 0.1.0 (NuGet: `Ppid.Captura.Maui`) |
| Expo / React Native (Android e iOS) | [expo/](expo/) | em desenvolvimento (npm: `@ppid-tecnologia/captura-expo`) |

O desenho da captura embutida (página hospedada, fragmento, eventos) está no resumo de design do repositório da plataforma PPID (repositório privado da PPID).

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
