// Relé de ensaio: abre uma sessão de Liveness ou um caso KYC na sandbox e serve a captureUrl UMA vez em
// 0.0.0.0:<porta> (o app de exemplo busca e abre). Nunca imprime a URL (tem o token): só id, validade e host.
//
// Uso: node abrir.mjs <.env.e2e> liveness|kyc [porta]
//   .env.e2e  arquivo do ppid-sdks com PPID_SDK_TEST_KEY (e, para KYC, PPID_KYC_TEMPLATE_ID)
//   porta     padrão 8787; no emulador Android, `adb reverse tcp:8787 tcp:8787` e relé http://127.0.0.1:8787
import { readFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { networkInterfaces } from 'node:os';
import { PpidClient } from '@ppid-tecnologia/sdk';

const [arquivoEnv, produto = 'liveness', porta = '8787'] = process.argv.slice(2);
if (!arquivoEnv || !['liveness', 'kyc'].includes(produto)) {
  console.error('uso: node abrir.mjs <.env.e2e> liveness|kyc [porta]');
  process.exit(2);
}

const env = Object.fromEntries(
  readFileSync(arquivoEnv, 'utf8')
    .split(/\r?\n/)
    .filter((l) => l.includes('=') && !l.startsWith('#'))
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

let id;
let expiraEm;
let captureUrl;
if (produto === 'liveness') {
  ({ id, expiraEm, captureUrl } = await ppid.liveness.abrirSessao({}));
} else {
  // O SDK de alto nível não tem KYC: usa o cliente gerado (POST /v1/kyc/casos).
  const caso = await ppid.api.v1.kyc.casos.post({
    templateId: env.PPID_KYC_TEMPLATE_ID,
    referenciaExterna: `ensaio-expo-${Date.now()}`,
    pessoa: env.PPID_KYC_CPF ? { cpf: env.PPID_KYC_CPF, nome: env.PPID_KYC_NOME } : undefined,
  });
  ({ id, expiraEm } = caso);
  captureUrl = caso.link;
}
console.log(produto, id, 'expira', expiraEm, 'host', new URL(captureUrl).host);

const servidor = createServer((_req, res) => {
  res.writeHead(200, { 'content-type': 'text/plain', 'cache-control': 'no-store' });
  res.end(captureUrl);
  console.log('entregue; encerrando');
  servidor.close();
});
servidor.listen(Number(porta), '0.0.0.0', () => {
  const ips = Object.values(networkInterfaces())
    .flat()
    .filter((i) => i && i.family === 'IPv4' && !i.internal)
    .map((i) => i.address);
  console.log('relé em', ips.map((ip) => `http://${ip}:${porta}`).join(' '));
});
