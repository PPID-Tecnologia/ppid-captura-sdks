using Ppid.Captura.Maui;

namespace Ppid.Captura.Maui.Testes;

public class UrlDeCapturaTestes
{
    private static readonly OpcoesCaptura Padrao = new();

    [Theory]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc#t=abc")]
    [InlineData("https://ppid.app.br/onboarding/kyc#t=abc")]
    [InlineData("https://ACME.PPID.APP.BR/onboarding/kyc#t=abc")]
    public void Aceita_hosts_permitidos(string url)
    {
        var uri = UrlDeCaptura.Validar(url, Padrao);
        Assert.Equal("https", uri.Scheme);
    }

    [Theory]
    [InlineData("http://acme.ppid.app.br/onboarding/kyc#t=abc")]
    [InlineData("https://ppid.app.br.evil.com/onboarding/kyc#t=abc")]
    [InlineData("https://evilppid.app.br/onboarding/kyc#t=abc")]
    [InlineData("https://x@acme.ppid.app.br/onboarding/kyc#t=abc")]
    [InlineData("https://x:y@acme.ppid.app.br/onboarding/kyc#t=abc")]
    [InlineData("https://acme.ppid.app.br:8443/onboarding/kyc#t=abc")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc#x=abc")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc?t=abc")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc#t=")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc#t=&t=abc")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc#t=abc&t=def")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/onboarding/kyc#t=abc")]
    [InlineData("")]
    public void Recusa_fora_das_regras(string url)
    {
        Assert.Throws<ArgumentException>(() => UrlDeCaptura.Validar(url, Padrao));
    }

    [Fact]
    public void Recusa_nulo()
    {
        Assert.Throws<ArgumentException>(() => UrlDeCaptura.Validar(null!, Padrao));
    }

    [Fact]
    public void Host_local_so_com_permissao()
    {
        const string url = "http://10.0.2.2:5173/onboarding/kyc#t=abc";
        Assert.Throws<ArgumentException>(() => UrlDeCaptura.Validar(url, Padrao));
        var uri = UrlDeCaptura.Validar(url, new OpcoesCaptura { PermitirHostLocal = true });
        Assert.Equal(5173, uri.Port);
    }

    [Fact]
    public void Host_local_continua_recusando_userinfo()
    {
        Assert.Throws<ArgumentException>(() => UrlDeCaptura.Validar(
            "http://x@10.0.2.2:5173/onboarding/kyc#t=abc", new OpcoesCaptura { PermitirHostLocal = true }));
    }

    [Fact]
    public void Montar_acrescenta_modo_lang_e_tema_no_fragmento()
    {
        var uri = new Uri("https://acme.ppid.app.br/onboarding/kyc#t=abc");
        var o = new OpcoesCaptura { Idioma = "en", Tema = TemaCaptura.Escuro };
        var montada = UrlDeCaptura.Montar(uri, o, temaEscuroDoSistema: false);
        Assert.Equal("t=abc&modo=embutido&lang=en&tema=escuro", montada.Fragment.TrimStart('#'));
        Assert.Equal(string.Empty, montada.Query);
        Assert.Equal("/onboarding/kyc", montada.AbsolutePath);
    }

    [Fact]
    public void Montar_omite_lang_sem_idioma_e_segue_o_sistema()
    {
        var uri = new Uri("https://acme.ppid.app.br/onboarding/kyc#t=abc");
        var o = new OpcoesCaptura();
        Assert.Equal("t=abc&modo=embutido&tema=escuro",
            UrlDeCaptura.Montar(uri, o, temaEscuroDoSistema: true).Fragment.TrimStart('#'));
        Assert.Equal("t=abc&modo=embutido&tema=claro",
            UrlDeCaptura.Montar(uri, o, temaEscuroDoSistema: false).Fragment.TrimStart('#'));
    }

    [Fact]
    public void Montar_tema_claro_ignora_o_sistema()
    {
        var uri = new Uri("https://acme.ppid.app.br/onboarding/kyc#t=abc");
        var o = new OpcoesCaptura { Tema = TemaCaptura.Claro };
        Assert.EndsWith("tema=claro", UrlDeCaptura.Montar(uri, o, temaEscuroDoSistema: true).Fragment);
    }

    [Fact]
    public void Montar_nao_duplica_parametros_ja_presentes()
    {
        var uri = new Uri("https://acme.ppid.app.br/onboarding/kyc#t=abc&modo=embutido&lang=es");
        var montada = UrlDeCaptura.Montar(uri, new OpcoesCaptura { Idioma = "pt-BR" }, false);
        Assert.Equal("t=abc&modo=embutido&lang=pt-BR&tema=claro", montada.Fragment.TrimStart('#'));
    }

    [Theory]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc#t=")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc#t=&t=abc")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc#t=abc&t=def")]
    public void Montar_recusa_token_vazio_ou_repetido(string url)
    {
        Assert.Throws<ArgumentException>(() => UrlDeCaptura.Montar(new Uri(url), new OpcoesCaptura(), false));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("pt-BR")]
    [InlineData("en")]
    [InlineData("es")]
    public void Aceita_idiomas_da_pagina(string? idioma)
    {
        UrlDeCaptura.Validar("https://acme.ppid.app.br/onboarding/kyc#t=abc", new OpcoesCaptura { Idioma = idioma });
    }

    [Theory]
    [InlineData("")]
    [InlineData("pt-br")]
    [InlineData("PT-BR")]
    [InlineData("pt")]
    [InlineData("en-US")]
    [InlineData("fr")]
    public void Recusa_outro_idioma(string idioma)
    {
        Assert.Throws<ArgumentException>(() => UrlDeCaptura.Validar(
            "https://acme.ppid.app.br/onboarding/kyc#t=abc", new OpcoesCaptura { Idioma = idioma }));
    }
}
