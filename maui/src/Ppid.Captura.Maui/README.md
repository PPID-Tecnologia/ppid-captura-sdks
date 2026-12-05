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
});

switch (resultado.Tipo)
{
    case TipoResultado.Concluida: /* consulte o resultado no seu backend */ break;
    case TipoResultado.Encerrada: /* resultado.Detalhe = motivo */ break;
    case TipoResultado.Erro:      /* resultado.Detalhe = código */ break;
    case TipoResultado.Fechada:   /* a pessoa saiu sem concluir */ break;
}
```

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
- Abre o seletor de arquivos do aparelho (imagens e PDF) quando a página pede o documento.
- Abre no navegador do aparelho os links `https` de fora da captura e bloqueia os demais esquemas.
- Não expõe interface JavaScript à página, não guarda cache do conteúdo e limpa cache e cookies ao fechar.
- O botão voltar do sistema fecha a captura (resultado `Fechada`, se a página não terminou).

## Permissões

O pacote declara `CAMERA`, `ACCESS_FINE_LOCATION` e `ACCESS_COARSE_LOCATION` (câmera não obrigatória para instalar).

## Licença

Apache-2.0.
