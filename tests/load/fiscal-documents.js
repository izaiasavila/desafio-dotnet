// Teste de carga do envio e das consultas. Veja "Teste de carga" no README
import http from 'k6/http';
import exec from 'k6/execution';
import { check } from 'k6';
import { Counter } from 'k6/metrics';

const baseUrl = __ENV.BASE_URL || 'http://localhost:5251';
const headers = { Authorization: `Bearer ${__ENV.TOKEN}` };
const sample = open('../../docs/exemplos/nfe.xml');
const sampleKey = '26260511222333000181550010000001231123456789';

const throttled = new Counter('envios_recusados_pelo_limite');

const run = { executor: 'constant-vus', vus: 20, duration: '30s' };
const scenarios = {
  upload: { upload: { ...run, exec: 'upload' } },
  queries: { queries: { ...run, exec: 'queries' } },
  xml: { xml: { ...run, exec: 'downloadXml' } },
  mixed: {
    upload: { ...run, vus: 10, exec: 'upload' },
    queries: { ...run, vus: 10, exec: 'queries' },
    xml: { ...run, vus: 5, exec: 'downloadXml' },
  },
  // Roda com o limite normal da API: passam 100 envios por minuto e o resto recebe 429 (ADR 15)
  ratelimit: { ratelimit: { executor: 'shared-iterations', vus: 10, iterations: 150, exec: 'upload' } },
};

const scenario = __ENV.SCENARIO || 'mixed';

// Os limites vêm da primeira medição, com folga. Cada um também faz o k6 mostrar a latência daquele endpoint
export const options = {
  scenarios: scenarios[scenario],
  thresholds: scenario === 'ratelimit' ? { http_req_failed: ['rate<0.01'] } : {
    http_req_failed: ['rate<0.01'],
    'http_req_duration{name:envio}': ['p(95)<100'],
    'http_req_duration{name:listagem}': ['p(95)<300'],
    'http_req_duration{name:detalhe}': ['p(95)<50'],
    'http_req_duration{name:resumo}': ['p(95)<50'],
    'http_req_duration{name:xml}': ['p(95)<50'],
  },
};

if (scenario === 'ratelimit') {
  http.setResponseCallback(http.expectedStatuses(201, 429));
}

// As consultas precisam de documentos gravados
export function setup() {
  if (scenario === 'upload' || scenario === 'ratelimit') {
    return { ids: [] };
  }

  const ids = [];
  for (let i = 0; i < 20; i++) {
    const response = send();
    ids.push(response.json('id'));
  }
  return { ids };
}

export function upload() {
  const response = send();

  if (scenario === 'ratelimit') {
    if (response.status === 429) {
      throttled.add(1);
    }
    check(response, { 'gravado ou recusado pelo limite': (r) => r.status === 201 || r.status === 429 });
    return;
  }

  check(response, { 'gravado': (r) => r.status === 201 });
}

export function queries(data) {
  const id = pick(data.ids);

  const list = http.get(`${baseUrl}/api/documents?issuerUf=PE&pageSize=20`, { headers, tags: { name: 'listagem' } });
  const detail = http.get(`${baseUrl}/api/documents/${id}`, { headers, tags: { name: 'detalhe' } });
  const summary = http.get(`${baseUrl}/api/summaries?date=2026-05-10`, { headers, tags: { name: 'resumo' } });

  check(list, { 'listagem': (r) => r.status === 200 });
  check(detail, { 'detalhe': (r) => r.status === 200 });
  check(summary, { 'resumo': (r) => r.status === 200 });
}

export function downloadXml(data) {
  const response = http.get(`${baseUrl}/api/documents/${pick(data.ids)}/xml`, { headers, tags: { name: 'xml' } });
  check(response, { 'xml': (r) => r.status === 200 });
}

// Cada envio leva uma chave nova, para medir a gravação e não o reenvio (ADR 5)
function send() {
  const xml = sample.replace(sampleKey, newKey());
  return http.post(`${baseUrl}/api/documents`, { file: http.file(xml, 'nfe.xml', 'application/xml') }, { headers, tags: { name: 'envio' } });
}

// Mesma UF, mês, CNPJ e modelo do exemplo, com número e código aleatórios. O dígito verificador não é conferido
function newKey() {
  const number = String(exec.vu.idInTest * 100000 + exec.vu.iterationInInstance).padStart(9, '0');
  const code = String(Math.floor(Math.random() * 1e8)).padStart(8, '0');
  return `2626051122233300018155001${number}1${code}0`;
}

function pick(items) {
  return items[Math.floor(Math.random() * items.length)];
}
