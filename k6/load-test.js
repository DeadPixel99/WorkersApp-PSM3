// Experiment 3 Load Test
// IDENTICAL parameters to Experiments 1 & 2: 50 VUs, 5 minutes
// Per T25 (Методика оцінювання), ISO/IEC 14756
import http from 'k6/http';
import { sleep, check } from 'k6';
import { Rate, Trend } from 'k6/metrics';

const errorRate = new Rate('errors');
const responseTime = new Trend('response_time_ms');

export const options = {
  stages: [
    { duration: '30s', target: 50 },  // ramp up to 50 VU
    { duration: '4m',  target: 50 },  // steady state
    { duration: '30s', target: 0  },  // ramp down
  ],
  thresholds: {
    http_req_duration: ['p(95)<3000'],
    errors: ['rate<0.10'],
  },
};

const BASE_URL = __ENV.BASE_URL || 'http://localhost:8080';

export default function() {
  const responses = http.batch([
    ['GET', `${BASE_URL}/`],
    ['GET', `${BASE_URL}/health/live`],
    ['GET', `${BASE_URL}/Tasks`],
    ['GET', `${BASE_URL}/Chat`],
    ['GET', `${BASE_URL}/Goals`],
  ]);

  responses.forEach(res => {
    check(res, {
      'status 200 or 302': (r) =>
        r.status === 200 || r.status === 302,
    });
    errorRate.add(res.status >= 500);
    responseTime.add(res.timings.duration);
  });

  sleep(1);
}
