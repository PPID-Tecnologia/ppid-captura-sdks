namespace Ppid.Captura.Maui;

public enum TipoResultado { Concluida, Encerrada, Erro, Fechada }

/// <summary>Resultado final da captura entregue ao app. <c>Detalhe</c> é o motivo ou o código, quando houver.</summary>
public sealed record ResultadoCaptura(TipoResultado Tipo, string? Detalhe);
