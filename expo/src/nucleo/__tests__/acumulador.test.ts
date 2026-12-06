import { AcumuladorDeResultado } from '../acumulador';
import type { EventoCaptura, ResultadoCaptura } from '../tipos';

const PRONTA: EventoCaptura = { tipo: 'pronta' };
const CONCLUIDA: EventoCaptura = { tipo: 'concluida' };
const ENCERRADA: EventoCaptura = { tipo: 'encerrada', motivo: 'expirado' };
const ERRO: EventoCaptura = { tipo: 'erro', codigo: 'camera_indisponivel' };
const FECHAR: EventoCaptura = { tipo: 'fechar' };

function apos(...eventos: EventoCaptura[]): ResultadoCaptura {
  const a = new AcumuladorDeResultado();
  for (const e of eventos) a.registrar(e);
  return a.resultado;
}

describe('AcumuladorDeResultado', () => {
  it('sem evento final é fechada', () => {
    expect(apos()).toEqual({ tipo: 'fechada' });
    expect(apos(PRONTA, FECHAR)).toEqual({ tipo: 'fechada' });
  });

  it('erro depois concluida fica concluida', () => {
    expect(apos(ERRO, CONCLUIDA)).toEqual({ tipo: 'concluida' });
  });

  it('concluida é definitiva', () => {
    expect(apos(CONCLUIDA, ENCERRADA)).toEqual({ tipo: 'concluida' });
    expect(apos(CONCLUIDA, ERRO)).toEqual({ tipo: 'concluida' });
    expect(apos(CONCLUIDA, ERRO, ENCERRADA, FECHAR)).toEqual({ tipo: 'concluida' });
  });

  it('fora a concluida vale o último final', () => {
    expect(apos(ENCERRADA, ERRO)).toEqual({ tipo: 'erro', codigo: 'camera_indisponivel' });
    expect(apos(ERRO, ENCERRADA)).toEqual({ tipo: 'encerrada', motivo: 'expirado' });
  });

  it('só concluida e encerrada pedem fechamento', () => {
    const a = new AcumuladorDeResultado();
    expect(a.registrar(PRONTA)).toBe(false);
    expect(a.registrar(ERRO)).toBe(false);
    expect(a.registrar(FECHAR)).toBe(false);
    expect(a.registrar(CONCLUIDA)).toBe(true);
    expect(new AcumuladorDeResultado().registrar(ENCERRADA)).toBe(true);
  });
});
