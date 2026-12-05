# Ppid.Captura.Maui

Captura embutida da PPID para .NET MAUI. O pacote abre a página de captura da PPID (Liveness, KYC) numa tela modal
própria, com um WebView controlado em tela cheia, e devolve o resultado ao app quando a tela fecha.

Nesta versão: **Android** (API 24+), `net9.0-android` e `net10.0-android`. O iOS vem depois.

## Uso

Registre o SDK no `MauiProgram`:

```csharp
var builder = MauiApp.CreateBuilder();
builder.UseMauiApp<App>().UsePpidCaptura();
```

Abra a captura com o `captureUrl` que o backend do seu app recebeu da API da PPID:

```csharp
var resultado = await PpidCaptura.AbrirAsync(Navigation, captureUrl, new OpcoesCaptura
{
    Idioma = "pt-BR",              // opcional; sem ele a página segue o idioma do aparelho
    Tema = TemaCaptura.Sistema,     // Claro, Escuro ou Sistema
    AoEvento = e => { /* pronta, concluida, encerrada, erro, fechar */ },
    // FecharNoFim = false,         // padrão true: fecha sozinha 2 s depois de concluida ou encerrada
});

switch (resultado.Tipo)
{
    case TipoResultado.Concluida: /* consulte o resultado no seu backend */ break;
    case TipoResultado.Encerrada: /* resultado.Detalhe = motivo */ break;
    case TipoResultado.Erro:      /* resultado.Detalhe = código */ break;
    case TipoResultado.Fechada:   /* a pessoa saiu sem concluir */ break;
}
```

Vale o último evento final da página, mas `Concluida` é definitivo: um `encerrada` ou `erro` depois dele (por
exemplo, ao recarregar a página com o token já usado) não o troca.

A tela fecha sozinha 2 s depois de `concluida` ou `encerrada` (a página trava depois deles); `erro` nunca fecha (a
página pode tentar de novo). Com `FecharNoFim = false`, ela fica aberta até a pessoa fechar. O app também pode fechar
antes, chamando `Navigation.PopModalAsync()` de dentro do `AoEvento`.

`Idioma`, se usado, é exatamente `pt-BR`, `en` ou `es`; outro valor lança `ArgumentException`.

Uma captura por vez: enquanto uma está aberta, outra chamada a `AbrirAsync` (um toque duplo no botão, por exemplo)
falha com `InvalidOperationException` sem abrir nova tela. A tarefa sempre completa quando a tela sai, inclusive se
o app a tirar da pilha ou a janela for destruída (`Fechada`, se a página não terminou).
Atenção: se a atividade for recriada (rotação ou outra mudança de configuração que a `MainActivity` não declare em
`ConfigurationChanges`), a janela é destruída e a captura fecha como `Fechada`. A `MainActivity` do modelo do MAUI
já declara `ScreenSize`, `Orientation`, `UiMode`, `ScreenLayout`, `SmallestScreenSize` e `Density`; mantenha-os.

O resultado da verificação não vem para o app: ele continua no backend, pela API da PPID. O app recebe só o fim
da captura.

## O que o SDK faz

- Valida o `captureUrl` antes de abrir (HTTPS, host em `HostsPermitidos`, padrão `ppid.app.br` e subdomínios, com
  `#t=` no fragmento). Endereço inválido lança `ArgumentException` e nada é exibido.
- Pede câmera e localização ao sistema antes de liberá-las à página, e só para a origem da captura.
- Abre o seletor de arquivos do sistema, com os tipos que a página aceita, quando ela pede o documento. A página lê
  o arquivo direto do provedor (`content://`): nada é copiado para o disco do app.
- Abre no navegador do aparelho os links `https` de fora da captura, sem o fragmento, e bloqueia os demais esquemas.
- Não expõe interface JavaScript à página, não guarda cache do conteúdo e destrói o WebView da captura ao fechar.

## Atenções

- O SDK **não limpa** cache nem cookies do WebView ao fechar: no Android eles valem para todos os WebViews do app, e
  limpar apagaria o estado de outras telas. A página da captura não guarda nada no aparelho (o token fica só em
  memória; sem cookie, `localStorage` ou IndexedDB) e o conteúdo não vai ao cache.
- O botão voltar do sistema fecha a captura (resultado `Fechada`, se a página não terminou).

## Permissões

O pacote declara `CAMERA`, `ACCESS_FINE_LOCATION` e `ACCESS_COARSE_LOCATION` (câmera não obrigatória para instalar).

## Licença

Apache-2.0.
