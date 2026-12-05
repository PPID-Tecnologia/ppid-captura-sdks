// Abre uma sessão de Liveness ou um caso KYC na sandbox e entrega a captureUrl ao app de exemplo pelo adb,
// sem imprimir o token (só id, validade e host).
//
// Uso: node abrir.mjs <.env.e2e> <adb> liveness|kyc [pacote/atividade]
//   .env.e2e  arquivo do ppid-sdks com PPID_SDK_TEST_KEY (e, para KYC, PPID_KYC_TEMPLATE_ID)
//   adb       caminho do executável adb
import { readFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { PpidClient } from '@ppid-tecnologia/sdk';

const [arquivoEnv, adb, produto = 'liveness', componente = 'br.com.ppid.captura.exemplo/br.com.ppid.captura.exemplo.MainActivity'] = process.argv.slice(2);
if (!arquivoEnv || !adb || !['liveness', 'kyc'].includes(produto)) {
  console.error('uso: node abrir.mjs <.env.e2e> <adb> liveness|kyc [pacote/atividade]');
  process.exit(2);
}

const env = Object.fromEntries(
  readFileSync(arquivoEnv, 'utf8').split(/\r?\n/).filter((l) => l.includes('=') && !l.startsWith('#'))
    .map((l) => [l.slice(0, l.indexOf('=')), l.slice(l.indexOf('=') + 1)]),
);
if (!env.PPID_SDK_TEST_KEY) {
  console.error('PPID_SDK_TEST_KEY ausente no arquivo .env.e2e');
  process.exit(2);
}
if (produto === 'kyc' && !env.PPID_KYC_TEMPLATE_ID) {
  console.error('PPID_KYC_TEMPLATE_ID ausente no arquivo .env.e2e (necessário para kyc)');
  process.exit(2);
}
const ppid = new PpidClient({ chave: env.PPID_SDK_TEST_KEY });

let id, expiraEm, captureUrl;
if (produto === 'liveness') {
  const s = await ppid.liveness.abrirSessao({});
  ({ id, expiraEm, captureUrl } = s);
} else {
  // O SDK de alto nível não tem KYC: usa o cliente gerado (POST /v1/kyc/casos). O template é a chave do produto
  // `kyc` habilitado na sandbox; a pessoa é opcional (ao menos um dado). `prazoLinkHoras` só se o template permite.
  const caso = await ppid.api.v1.kyc.casos.post({
    templateId: env.PPID_KYC_TEMPLATE_ID,
    referenciaExterna: `ensaio-maui-${Date.now()}`,
    pessoa: env.PPID_KYC_CPF ? { cpf: env.PPID_KYC_CPF, nome: env.PPID_KYC_NOME } : undefined,
    ...(env.PPID_KYC_PRAZO_HORAS ? { prazoLinkHoras: Number(env.PPID_KYC_PRAZO_HORAS) } : {}),
  });
  id = caso.id;
  expiraEm = caso.expiraEm;
  captureUrl = caso.link;
}

console.log(produto, id, 'expira', expiraEm, 'host', new URL(captureUrl).host);
// `am start` passa o argumento por um shell no aparelho: aspas simples protegem o `#` do fragmento com o token.
execFileSync(adb, ['shell', 'am', 'start', '-n', componente, '--es', 'url', `'${captureUrl}'`], { stdio: 'inherit' });
