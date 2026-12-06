import type { Idioma, OpcoesCaptura } from '../tipos';
import { montarUrl, validarUrl } from '../url';

const KYC = 'https://acme.ppid.app.br/onboarding/kyc#t=abc';

describe('validarUrl', () => {
  it.each([KYC, 'https://ppid.app.br/onboarding/kyc#t=abc', 'https://ACME.PPID.APP.BR/onboarding/kyc#t=abc'])(
    'aceita host permitido: %s',
    (url) => {
      expect(validarUrl(url, {}).protocol).toBe('https:');
    },
  );

  it.each([
    ['http://acme.ppid.app.br/onboarding/kyc#t=abc', 'https'],
    ['https://ppid.app.br.evil.com/onboarding/kyc#t=abc', 'hosts permitidos'],
    ['https://evilppid.app.br/onboarding/kyc#t=abc', 'hosts permitidos'],
    ['https://x@acme.ppid.app.br/onboarding/kyc#t=abc', 'credenciais'],
    ['https://u:p@acme.ppid.app.br/onboarding/kyc#t=abc', 'credenciais'],
    ['https://acme.ppid.app.br:8443/onboarding/kyc#t=abc', 'porta'],
    ['https://acme.ppid.app.br/onboarding/kyc', 'token'],
    ['https://acme.ppid.app.br/onboarding/kyc#x=abc', 'token'],
    ['https://acme.ppid.app.br/onboarding/kyc?t=abc', 'token'],
    ['https://acme.ppid.app.br/onboarding/kyc#t=', 'token'],
    ['https://acme.ppid.app.br/onboarding/kyc#t=&t=abc', 'token'],
    ['https://acme.ppid.app.br/onboarding/kyc#t=abc&t=def', 'token'],
    ['https://acme.ppid.app.br/outra#t=abc', 'caminho'],
    ['https://acme.ppid.app.br/onboardingx/kyc#t=abc', 'caminho'],
    ['javascript:alert(1)', 'https'],
    ['/onboarding/kyc#t=abc', 'absoluta'],
    ['', 'absoluta'],
  ])('recusa %s', (url, mensagem) => {
    expect(() => validarUrl(url, {})).toThrow(mensagem);
  });

  it('recusa valor que não é texto', () => {
    expect(() => validarUrl(undefined as unknown as string, {})).toThrow('absoluta');
  });

  it('host local só com permissão', () => {
    const url = 'http://10.0.2.2:5173/onboarding/kyc#t=abc';
    expect(() => validarUrl(url, {})).toThrow();
    expect(validarUrl(url, { permitirHostLocal: true }).port).toBe('5173');
    expect(validarUrl('http://localhost:5173/onboarding/liveness#t=a', { permitirHostLocal: true }).host).toBe(
      'localhost:5173',
    );
    expect(validarUrl('http://app.localhost/onboarding/kyc#t=a', { permitirHostLocal: true }).hostname).toBe(
      'app.localhost',
    );
    expect(validarUrl('http://[::1]:5173/onboarding/kyc#t=a', { permitirHostLocal: true }).port).toBe('5173');
  });

  it('host local continua recusando credenciais', () => {
    expect(() => validarUrl('http://x@10.0.2.2:5173/onboarding/kyc#t=abc', { permitirHostLocal: true })).toThrow(
      'credenciais',
    );
  });

  it('hostsPermitidos troca a lista padrão', () => {
    const o: OpcoesCaptura = { hostsPermitidos: ['exemplo.com.br'] };
    expect(validarUrl('https://a.exemplo.com.br/onboarding/kyc#t=abc', o).hostname).toBe('a.exemplo.com.br');
    expect(() => validarUrl(KYC, o)).toThrow('hosts permitidos');
  });

  it.each([undefined, 'pt-BR', 'en', 'es'])('aceita idioma %s', (idioma) => {
    expect(() => validarUrl(KYC, { idioma: idioma as Idioma | undefined })).not.toThrow();
  });

  it.each(['', 'pt-br', 'PT-BR', 'pt', 'en-US', 'fr'])('recusa idioma %s', (idioma) => {
    expect(() => validarUrl(KYC, { idioma: idioma as Idioma })).toThrow('Idioma');
  });

  it('a mensagem de erro nunca traz o token', () => {
    expect(() => validarUrl('http://acme.ppid.app.br/onboarding/kyc#t=segredo', {})).toThrow(
      expect.objectContaining({ message: expect.not.stringContaining('segredo') }),
    );
  });
});

describe('montarUrl', () => {
  it('acrescenta modo, lang e tema no fragmento', () => {
    expect(montarUrl(new URL(KYC), { idioma: 'en', tema: 'escuro' }, false)).toBe(
      'https://acme.ppid.app.br/onboarding/kyc#t=abc&modo=embutido&lang=en&tema=escuro',
    );
  });

  it('sem idioma omite lang e segue o sistema', () => {
    expect(montarUrl(new URL(KYC), {}, true)).toBe(
      'https://acme.ppid.app.br/onboarding/kyc#t=abc&modo=embutido&tema=escuro',
    );
    expect(montarUrl(new URL(KYC), {}, false)).toBe(
      'https://acme.ppid.app.br/onboarding/kyc#t=abc&modo=embutido&tema=claro',
    );
  });

  it('tema claro ignora o sistema', () => {
    expect(montarUrl(new URL(KYC), { tema: 'claro' }, true)).toMatch(/tema=claro$/);
  });

  it('não duplica parâmetros já presentes', () => {
    const u = new URL('https://acme.ppid.app.br/onboarding/kyc#t=abc&modo=embutido&lang=es');
    expect(montarUrl(u, { idioma: 'pt-BR' }, false)).toBe(
      'https://acme.ppid.app.br/onboarding/kyc#t=abc&modo=embutido&lang=pt-BR&tema=claro',
    );
  });

  it('mantém a query, tira extras do fragmento e passa o token intacto', () => {
    const u = new URL('https://x.ppid.app.br/onboarding/liveness?a=1#x=1&t=ab%2Bc%3D');
    expect(montarUrl(u, { idioma: 'en' }, true)).toBe(
      'https://x.ppid.app.br/onboarding/liveness?a=1#t=ab%2Bc%3D&modo=embutido&lang=en&tema=escuro',
    );
  });

  it.each([
    'https://acme.ppid.app.br/onboarding/kyc#t=',
    'https://acme.ppid.app.br/onboarding/kyc#t=&t=abc',
    'https://acme.ppid.app.br/onboarding/kyc#t=abc&t=def',
  ])('recusa token vazio ou repetido: %s', (url) => {
    expect(() => montarUrl(new URL(url), {}, false)).toThrow('token');
  });
});

// React Native sem Expo usa o `URL` do próprio RN (regex, sem normalizar): a validação não pode depender do parser.
describe('validarUrl com o URL do React Native', () => {
  const urlDoNode = globalThis.URL;
  beforeAll(() => {
    globalThis.URL = jest.requireActual('react-native/Libraries/Blob/URL').URL;
  });
  afterAll(() => {
    globalThis.URL = urlDoNode;
  });

  it('aceita a URL válida', () => {
    expect(validarUrl(KYC, {}).hostname).toBe('acme.ppid.app.br');
  });

  it.each([
    ['https://evil.com\\.ppid.app.br/onboarding/liveness#t=x', 'hosts permitidos'],
    ['https://evil.com%5C.ppid.app.br/onboarding/liveness#t=x', 'hosts permitidos'],
    ['https://acme.ppid.app.br/onboarding/../x#t=x', 'caminho'],
    ['https://acme.ppid.app.br/onboarding/%2e%2e/x#t=x', 'caminho'],
    ['https://acme.ppid.app.br/onboarding\\..\\x#t=x', 'caminho'],
    ['https://x@acme.ppid.app.br/onboarding/kyc#t=abc', 'credenciais'],
    [' https://acme.ppid.app.br/onboarding/kyc#t=abc', 'absoluta'],
  ])('recusa %s', (url, mensagem) => {
    expect(() => validarUrl(url, {})).toThrow(mensagem);
  });
});
