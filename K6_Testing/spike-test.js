import http from 'k6/http';
import { sleep } from 'k6';
import { check } from 'k6';

export const options = {
    stages: [
        { duration: '20s', target: 10000 },
        { duration: '10s', target: 0 },
    ],
    thresholds: {
        http_req_failed: ['rate<0.01'],
        http_req_duration: ['p(95)<1500', 'p(99)<3000'],
        checks: ['rate>0.95'],
    },
}

export default function () {
    const homeResponse = http.get('https://quickpizza.grafana.com/test.k6.io');
    check(homeResponse, {
        'home status is 200': (response) => response.status === 200,
        'home response received within 1.5s': (response) => response.timings.duration < 1500,
    });
    sleep(1)

    const contactsResponse = http.get('https://quickpizza.grafana.com/test.k6.io/contacts.php');
    check(contactsResponse, {
        'contacts status is 200': (response) => response.status === 200,
        'contacts response received within 1.5s': (response) => response.timings.duration < 1500,
    });
    sleep(2);

    const newsResponse = http.get('https://quickpizza.grafana.com/test.k6.io/news.php');
    check(newsResponse, {
        'news status is 200': (response) => response.status === 200,
        'news response received within 1.5s': (response) => response.timings.duration < 1500,
    });
    sleep(2)
}
