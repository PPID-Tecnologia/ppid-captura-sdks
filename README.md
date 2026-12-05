# ppid-captura-sdks

SDKs de captura embutida da PPID: hospedam a página de captura da PPID (onboarding/KYC) dentro do app do cliente,
em um WebView, e devolvem o resultado ao app por eventos.

| Plataforma | Pasta | Estado |
| --- | --- | --- |
| .NET MAUI (Android) | [maui/](maui/) | em construção |

O desenho da captura embutida (página hospedada, fragmento, eventos) está no resumo de design do repositório da plataforma PPID (repositório privado da PPID).

## Como funciona

1. O backend do cliente cria o link de captura pela API da PPID e entrega o `captureUrl` ao app.
2. O SDK valida o endereço (HTTPS, host da lista permitida, sem `userinfo`, com `#t=` no fragmento) e abre a página
   com `#t=<token>&modo=embutido&lang=…&tema=…`. O token fica só no fragmento: nunca vai na query nem em log.
3. A página avisa o app navegando para `/onboarding/eventos/<evento>` no mesmo host (`pronta`, `concluida`,
   `encerrada?motivo=`, `erro?codigo=`, `fechar`). O SDK intercepta essas navegações e as converte em eventos.
4. Qualquer outro endereço fora do host da captura é aberto no navegador do aparelho ou bloqueado
   (`javascript:`, `intent:`, `file:`).

## Núcleo sem MAUI

A lógica de URL, hosts e eventos fica em `maui/src/Ppid.Captura.Maui/Nucleo` e não depende de MAUI nem de Android,
de modo que é testada em um projeto `net10.0` comum:

```
dotnet test maui/tests/Ppid.Captura.Maui.Testes
```

## Licença

Apache-2.0. Veja [LICENSE](LICENSE).
