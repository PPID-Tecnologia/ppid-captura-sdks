import type { EventoCaptura, ResultadoCaptura } from './tipos';

/** Junta os eventos no resultado final: `concluida` é definitivo; fora ele vale o último final. */
export class AcumuladorDeResultado {
  private atual: ResultadoCaptura = { tipo: 'fechada' };

  /** Registra o evento; devolve `true` quando ele pede o fechamento automático (`concluida`/`encerrada`). */
  registrar(evento: EventoCaptura): boolean {
    switch (evento.tipo) {
      case 'pronta':
      case 'fechar':
        return false;
      case 'concluida':
        this.atual = { tipo: 'concluida' };
        return true;
      case 'encerrada':
      case 'erro':
        if (this.atual.tipo !== 'concluida') this.atual = evento;
        return evento.tipo === 'encerrada';
    }
  }

  get resultado(): ResultadoCaptura {
    return this.atual;
  }
}
