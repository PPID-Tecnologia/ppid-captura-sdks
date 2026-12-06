import { classificar, lerEvento, semFragmento } from '../navegacao';

const CAPTURA = new URL('https://acme.ppid.app.br/onboarding/kyc#t=abc');

describe('classificar', () => {
  it.each([
    ['https://acme.ppid.app.br/onboarding/kyc', 'carregar'],
    ['https://ACME.ppid.app.br/onboarding/outra', 'carregar'],
    ['https://acme.ppid.app.br/onboarding/eventos/concluida', 'evento'],
    ['https://acme.ppid.app.br/onboarding/eventos/encerrada?motivo=expirado', 'evento'],
    ['https://outro.com/', 'externo'],
    ['https://acme.ppid.app.br.evil.com/onboarding/eventos/fechar', 'externo'],
    ['https://acme.ppid.app.br:444/onboarding/kyc', 'externo'],
    ['http://acme.ppid.app.br/onboarding/kyc', 'bloquear'],
    ['http://outro.com/termos', 'bloquear'],
    ['javascript:alert(1)', 'bloquear'],
    ['intent://scan/#Intent;scheme=zxing;end', 'bloquear'],
    ['file:///sdcard/x', 'bloquear'],
    ['data:text/html,x', 'bloquear'],
    ['about:blank', 'bloquear'],
    ['não é url', 'bloquear'],
  ])('%s → %s', (alvo, esperado) => {
    expect(classificar(CAPTURA, alvo)).toBe(esperado);
  });

  it('porta explícita igual à padrão é a mesma origem', () => {
    expect(classificar(CAPTURA, 'https://acme.ppid.app.br:443/onboarding/kyc')).toBe('carregar');
  });
});

describe('lerEvento', () => {
  it.each(['pronta', 'concluida', 'fechar'] as const)('lê %s', (nome) => {
    expect(lerEvento(`https://acme.ppid.app.br/onboarding/eventos/${nome}`)).toEqual({ tipo: nome });
  });

  it('lê motivo e código', () => {
    expect(lerEvento('https://acme.ppid.app.br/onboarding/eventos/encerrada?motivo=expirado')).toEqual({
      tipo: 'encerrada',
      motivo: 'expirado',
    });
    expect(lerEvento('https://acme.ppid.app.br/onboarding/eventos/erro?codigo=camera%25negada')).toEqual({
      tipo: 'erro',
      codigo: 'camera%negada',
    });
    expect(lerEvento('https://acme.ppid.app.br/onboarding/eventos/erro?codigo=sem+camera')).toEqual({
      tipo: 'erro',
      codigo: 'sem camera',
    });
  });

  it('encerrada e erro sem detalhe não trazem a chave', () => {
    expect(lerEvento('https://acme.ppid.app.br/onboarding/eventos/encerrada')).toEqual({ tipo: 'encerrada' });
    expect(lerEvento('https://acme.ppid.app.br/onboarding/eventos/erro?codigo=')).toEqual({ tipo: 'erro' });
  });

  it.each([
    'https://acme.ppid.app.br/onboarding/eventos/desconhecido',
    'https://acme.ppid.app.br/onboarding/eventos/',
    'https://acme.ppid.app.br/onboarding/eventos/concluida/x',
    'https://acme.ppid.app.br/onboarding/kyc',
    'não é url',
  ])('desconhecido vira null: %s', (url) => {
    expect(lerEvento(url)).toBeNull();
  });

  it('o evento não carrega a URL', () => {
    const e = lerEvento('https://acme.ppid.app.br/onboarding/eventos/encerrada?motivo=expirado#t=segredo');
    const s = JSON.stringify(e);
    expect(s).not.toContain('acme');
    expect(s).not.toContain('http');
    expect(s).not.toContain('segredo');
  });
});

describe('semFragmento', () => {
  it.each([
    ['https://outro.com/termo#secao', 'https://outro.com/termo'],
    ['https://outro.com/termo?x=1#t=abc', 'https://outro.com/termo?x=1'],
    ['https://outro.com/termo#', 'https://outro.com/termo'],
    ['https://outro.com/termo', 'https://outro.com/termo'],
  ])('%s → %s', (alvo, esperado) => {
    expect(semFragmento(alvo)).toBe(esperado);
  });
});
