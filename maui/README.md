# Captura embutida da PPID para .NET MAUI

Guia de integração do pacote `Ppid.Captura.Maui` (Android, `net9.0-android` e `net10.0-android`). Para a referência
do pacote (opções, o que o SDK faz, permissões), veja o [README do pacote](src/Ppid.Captura.Maui/README.md).

## Fluxo

1. **Backend do cliente** cria a operação na API da PPID e devolve ao app **só o `captureUrl`** (no KYC, o `link` do
   caso). A chave de API da PPID nunca vai para o app. Vale para a Liveness avulsa, a Liveness passiva
   (`POST /v1/liveness-passiva`) e o KYC. Com o SDK de servidor da PPID (`@ppid-tecnologia/sdk`, `Ppid.Sdk`, Java,
   PHP ou Go, versão 0.3.0 ou mais nova), a Liveness avulsa (`liveness.abrirSessao`) e a passiva
   (`livenessPassiva.abrirCaptura`) devolvem o `captureUrl` pelo atalho; o KYC se cria por HTTP ou pelo
   cliente gerado. Veja a tabela de produtos no [README do repositório](../README.md#produtos).
2. **App** abre a captura com esse endereço e espera o fim da tela.
3. **Backend** consulta o resultado (aguardar a sessão ou receber o webhook). É ele que decide: o app só sabe que a
   captura terminou, nunca o veredito.

## No app

Instale o pacote:

```
dotnet add package Ppid.Captura.Maui
```

Registre no `MauiProgram.cs`:

```csharp
builder.UseMauiApp<App>().UsePpidCaptura();
```

Abra a captura a partir de uma página, com o `captureUrl` recebido do seu backend:

```csharp
var resultado = await PpidCaptura.AbrirAsync(Navigation, captureUrl, new OpcoesCaptura
{
    Idioma = "pt-BR",
    Tema = TemaCaptura.Sistema,
});

if (resultado.Tipo == TipoResultado.Concluida)
{
    // Pergunte ao SEU backend o resultado; não decida pelo que o app recebeu.
}
```

Resultados: `Concluida` (a pessoa terminou a captura), `Encerrada` (a PPID encerrou; `Detalhe` traz o motivo),
`Erro` (`Detalhe` traz o código) e `Fechada` (saiu sem concluir, inclusive pelo botão voltar). Vale o último evento
final da página, mas `Concluida` é definitivo: nenhum evento depois dele o troca. **Nenhum deles é aprovação ou
reprovação**: o resultado da verificação só existe no backend.

A tela **fecha sozinha 2 s depois** de `Concluida` ou `Encerrada` (a página trava depois deles). Para mantê-la
aberta até a pessoa fechar, use `FecharNoFim = false`. `Erro` nunca fecha a tela (a página pode tentar de novo). O app
também pode fechar antes, chamando `Navigation.PopModalAsync()` de dentro do `AoEvento`.

## Permissões

O pacote já declara `CAMERA`, `ACCESS_FINE_LOCATION` e `ACCESS_COARSE_LOCATION`; o SDK pede ao sistema, na hora
certa, e só libera à página da captura.
O app não precisa declará-las de novo no `AndroidManifest.xml`.

## Atenções

- **Android apenas** na 0.1.0. iOS ainda não é suportado (vem depois).
- **Uma captura por vez**: chamar `AbrirAsync` com outra aberta lança `InvalidOperationException`. Desabilite o botão
  enquanto a tarefa não completa.
- **`MainActivity`**: mantenha `ConfigurationChanges` do modelo do MAUI (`ScreenSize`, `Orientation`, `UiMode`,
  `ScreenLayout`, `SmallestScreenSize`, `Density`). Se a atividade for recriada com a captura aberta, ela fecha como
  `Fechada`.
- O `captureUrl` é validado antes de abrir (HTTPS, host `ppid.app.br` e subdomínios, com `#t=` no fragmento). Não
  o registre em log nem o guarde: o token no fragmento é de uso único. `Idioma`, se usado, é exatamente `pt-BR`, `en`
  ou `es` (outro valor lança `ArgumentException`).
- **Estado do WebView**: o SDK não limpa cache nem cookies ao fechar, porque no Android eles valem para todos os
  WebViews do app (limpar apagaria o login de outras telas). A página da captura não guarda nada no aparelho: o token
  fica só em memória, sem cookie, `localStorage` ou IndexedDB, e o conteúdo não vai ao cache (`NoCache`). O WebView da
  captura é destruído ao fechar.
- **Documento por anexo**: o seletor é o do sistema e a página lê o arquivo direto do provedor (`content://`); o SDK
  não copia o documento para o disco do app.

## Exemplo e ensaio

[`exemplos/Exemplo.Maui`](exemplos/Exemplo.Maui) é um app mínimo que recebe o `captureUrl` por intent e abre a
captura. O roteiro para ensaiar num aparelho real está em [`ensaio/README.md`](ensaio/README.md).
