using Ppid.Captura.Maui;

namespace Ppid.Captura.Maui.Testes;

public class NavegacaoTestes
{
    private static readonly Uri Captura = new("https://acme.ppid.app.br/onboarding/kyc#t=abc");

    [Theory]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc", Destino.Carregar)]
    [InlineData("https://ACME.ppid.app.br/onboarding/outra", Destino.Carregar)]
    [InlineData("https://acme.ppid.app.br/onboarding/eventos/concluida", Destino.Evento)]
    [InlineData("https://acme.ppid.app.br/onboarding/eventos/encerrada?motivo=expirado", Destino.Evento)]
    [InlineData("https://outro.com/", Destino.Externo)]
    [InlineData("https://acme.ppid.app.br.evil.com/onboarding/eventos/fechar", Destino.Externo)]
    [InlineData("http://acme.ppid.app.br/onboarding/kyc", Destino.Bloquear)]
    [InlineData("javascript:alert(1)", Destino.Bloquear)]
    [InlineData("intent://scan/#Intent;scheme=zxing;end", Destino.Bloquear)]
    [InlineData("file:///sdcard/x", Destino.Bloquear)]
    [InlineData("data:text/html,x", Destino.Bloquear)]
    [InlineData("about:blank", Destino.Bloquear)]
    public void Classifica_o_destino(string alvo, Destino esperado)
    {
        Assert.Equal(esperado, Navegacao.Classificar(Captura, new Uri(alvo)));
    }

    [Theory]
    [InlineData("pronta", TipoEvento.Pronta, null)]
    [InlineData("concluida", TipoEvento.Concluida, null)]
    [InlineData("fechar", TipoEvento.Fechar, null)]
    public void Le_eventos_sem_detalhe(string nome, TipoEvento tipo, string? detalhe)
    {
        var e = Navegacao.LerEvento(new Uri($"https://acme.ppid.app.br/onboarding/eventos/{nome}"));
        Assert.Equal(new EventoCaptura(tipo, detalhe), e);
    }

    [Fact]
    public void Le_motivo_e_codigo()
    {
        Assert.Equal(new EventoCaptura(TipoEvento.Encerrada, "expirado"),
            Navegacao.LerEvento(new Uri("https://acme.ppid.app.br/onboarding/eventos/encerrada?motivo=expirado")));
        Assert.Equal(new EventoCaptura(TipoEvento.Erro, "camera%negada"),
            Navegacao.LerEvento(new Uri("https://acme.ppid.app.br/onboarding/eventos/erro?codigo=camera%25negada")));
    }

    [Theory]
    [InlineData("https://acme.ppid.app.br/onboarding/eventos/desconhecido")]
    [InlineData("https://acme.ppid.app.br/onboarding/eventos/")]
    [InlineData("https://acme.ppid.app.br/onboarding/eventos/concluida/x")]
    [InlineData("https://acme.ppid.app.br/onboarding/kyc")]
    public void Evento_desconhecido_vira_nulo(string url)
    {
        Assert.Null(Navegacao.LerEvento(new Uri(url)));
    }

    [Fact]
    public void ToString_do_evento_nao_traz_a_url()
    {
        var e = Navegacao.LerEvento(new Uri("https://acme.ppid.app.br/onboarding/eventos/encerrada?motivo=expirado#t=segredo"))!;
        var s = e.ToString();
        Assert.DoesNotContain("acme", s);
        Assert.DoesNotContain("http", s);
        Assert.DoesNotContain("segredo", s);
    }

    [Theory]
    [InlineData("https://outro.com/termo#secao", "https://outro.com/termo")]
    [InlineData("https://outro.com/termo?x=1#t=abc", "https://outro.com/termo?x=1")]
    [InlineData("https://outro.com/termo#", "https://outro.com/termo")]
    [InlineData("https://outro.com/termo", "https://outro.com/termo")]
    public void Tira_o_fragmento_antes_do_navegador(string alvo, string esperado)
    {
        var limpo = Navegacao.SemFragmento(new Uri(alvo));
        Assert.Equal(esperado, limpo.AbsoluteUri);
        Assert.DoesNotContain('#', limpo.AbsoluteUri);
    }
}
