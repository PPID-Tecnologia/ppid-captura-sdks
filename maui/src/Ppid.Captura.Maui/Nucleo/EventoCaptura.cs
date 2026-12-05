namespace Ppid.Captura.Maui;

public enum TipoEvento { Pronta, Concluida, Encerrada, Erro, Fechar }

/// <summary>Evento reportado pela página. <c>Detalhe</c> é o motivo (encerrada) ou o código (erro); nunca uma URL.</summary>
public sealed record EventoCaptura(TipoEvento Tipo, string? Detalhe);
