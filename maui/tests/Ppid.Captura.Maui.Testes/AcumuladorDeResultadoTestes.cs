using Ppid.Captura.Maui;

namespace Ppid.Captura.Maui.Testes;

public class AcumuladorDeResultadoTestes
{
    private static readonly EventoCaptura Pronta = new(TipoEvento.Pronta, null);
    private static readonly EventoCaptura Concluida = new(TipoEvento.Concluida, null);
    private static readonly EventoCaptura Encerrada = new(TipoEvento.Encerrada, "expirado");
    private static readonly EventoCaptura Erro = new(TipoEvento.Erro, "camera_indisponivel");
    private static readonly EventoCaptura Fechar = new(TipoEvento.Fechar, null);

    private static ResultadoCaptura Apos(params EventoCaptura[] eventos)
    {
        var a = new AcumuladorDeResultado();
        foreach (var e in eventos) a.Registrar(e);
        return a.Resultado;
    }

    [Fact]
    public void Sem_evento_final_e_fechada()
    {
        Assert.Equal(new ResultadoCaptura(TipoResultado.Fechada, null), Apos());
        Assert.Equal(new ResultadoCaptura(TipoResultado.Fechada, null), Apos(Pronta, Fechar));
    }

    [Fact]
    public void Erro_depois_concluida_fica_concluida()
    {
        Assert.Equal(new ResultadoCaptura(TipoResultado.Concluida, null), Apos(Erro, Concluida));
    }

    [Fact]
    public void Concluida_e_definitiva()
    {
        Assert.Equal(new ResultadoCaptura(TipoResultado.Concluida, null), Apos(Concluida, Encerrada));
        Assert.Equal(new ResultadoCaptura(TipoResultado.Concluida, null), Apos(Concluida, Erro));
        Assert.Equal(new ResultadoCaptura(TipoResultado.Concluida, null), Apos(Concluida, Erro, Encerrada, Fechar));
    }

    [Fact]
    public void Fora_a_concluida_vale_o_ultimo_final()
    {
        Assert.Equal(new ResultadoCaptura(TipoResultado.Erro, "camera_indisponivel"), Apos(Encerrada, Erro));
        Assert.Equal(new ResultadoCaptura(TipoResultado.Encerrada, "expirado"), Apos(Erro, Encerrada));
    }

    [Fact]
    public void So_concluida_e_encerrada_pedem_fechamento()
    {
        var a = new AcumuladorDeResultado();
        Assert.False(a.Registrar(Pronta));
        Assert.False(a.Registrar(Erro));
        Assert.False(a.Registrar(Fechar));
        Assert.True(a.Registrar(Concluida));
        Assert.True(new AcumuladorDeResultado().Registrar(Encerrada));
    }
}
