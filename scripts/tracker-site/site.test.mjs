// node --test scripts/tracker-site/
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { site } from './site.js';

const page = readFileSync(new URL('./page.html', import.meta.url), 'utf8'), home = 'https://tracker.example';
const members = new Set(['member-token']);
let asked = [];
globalThis.fetch = async (where, how = {}) => {
  const url = new URL(where), token = how.headers?.Authorization?.slice(7);
  asked.push([url.host + url.pathname + url.search, token]);
  if (url.pathname.startsWith('/app-manifests/')) return Response.json({ client_id: 'id1', client_secret: 'secret1', pem: 'PRIVATE', html_url: 'https://github.com/apps/exilex2-tracker', owner: { login: url.pathname.includes('mine') ? 'TheEvilLarry' : 'Somebody' } });
  if (url.pathname === '/login/oauth/access_token') return Response.json({ access_token: how.body.get('code') === 'good' ? 'member-token' : 'stranger-token', expires_in: 28800 });
  if (!members.has(token)) return new Response('{"message":"Not Found"}', { status: 404 });
  return Response.json(url.pathname.endsWith('/issues') ? [{ number: 1 }] : [{ id: 'SAVE-01' }]);
};

function browser(env) {
  const jar = {}, run = site(page);
  return async (path, more = {}) => {
    const answer = await run(new Request(home + path, { headers: { Cookie: Object.entries(jar).map(c => c.join('=')).join('; ') }, ...more }), env);
    for (const line of answer.headers.getSetCookie()) {
      assert.match(line, /^__Host-\w+=[^;]*; Path=\/; Secure; HttpOnly; SameSite=Lax; Max-Age=\d+$/);
      const [name, value] = line.split(';')[0].split(/=(.*)/s);
      if (line.endsWith('Max-Age=0')) delete jar[name]; else jar[name] = value;
    }
    return Object.assign(answer, { jar, to: answer.headers.get('Location') });
  };
}
const store = start => { const kept = { ...start }; return { kept, APP: { get: async k => kept[k] && JSON.parse(kept[k]), put: async (k, v) => { kept[k] = v; } } }; };
const ready = () => store({ app: JSON.stringify({ id: 'id1', secret: 'secret1' }) });
async function signIn(go, code) {
  const state = new URL((await go('/login')).to).searchParams.get('state');
  return go(`/callback?code=${code}&state=${state}`);
}

test('a member sees the page and the data with the own token', async () => {
  const go = browser(ready());
  assert.match(await (await go('/')).text(), /Sign in with GitHub/);
  assert.equal((await signIn(go, 'good')).to, '/');
  assert.match(await (await go('/')).text(), /Feature roadmap/);
  asked = [];
  assert.deepEqual(await (await go('/api/tasks')).json(), [{ id: 'SAVE-01' }]);
  assert.deepEqual(await (await go('/api/issues?page=2')).json(), [{ number: 1 }]);
  assert.deepEqual(asked.map(a => a[1]), ['member-token', 'member-token']);
  await go('/logout');
  assert.equal((await go('/api/tasks')).status, 401);
});

test('a stranger gets nothing', async () => {
  const go = browser(ready());
  asked = [];
  assert.equal((await go('/api/tasks')).status, 401);
  assert.equal(asked.length, 0);
  assert.equal((await signIn(go, 'bad')).status, 403);
  assert.doesNotMatch(await (await go('/')).text(), /Feature roadmap/);
  assert.equal((await go('/api/issues')).status, 401);
});

test('somebody who was removed is out at once', async () => {
  const go = browser(ready());
  await signIn(go, 'good');
  members.delete('member-token');
  assert.equal((await go('/api/tasks')).status, 401);
  members.add('member-token');
});

test('a changed session and a foreign sign-in are refused', async () => {
  const go = browser(ready()), answer = await signIn(go, 'good');
  assert.ok(!JSON.stringify(answer.jar).includes('member-token'));
  const kept = answer.jar['__Host-session'];
  answer.jar['__Host-session'] = kept.slice(0, -2) + (kept.endsWith('AA') ? 'BB' : 'AA');
  assert.equal((await go('/api/tasks')).status, 401);
  assert.equal((await go('/callback?code=good&state=forged')).status, 400);
  assert.equal((await browser(ready())('/callback?code=good')).status, 400);
});

test('only three addresses of GitHub can be reached', async () => {
  const go = browser(ready());
  await signIn(go, 'good');
  asked = [];
  for (const path of ['/api/issues?page=1%26x=1', '/api/issues?page=../../x', '/api/contents', '/api/tasks/../../user', '/x']) assert.equal((await go(path)).status, 404, path);
  assert.equal((await go('/api/tasks', { method: 'POST' })).status, 405);
  assert.equal(asked.length, 0);
});

test('the setup works once, and only for the owner', async () => {
  const env = store({}), go = browser(env);
  assert.equal((await go('/')).status, 503);
  const start = async () => (await (await go('/setup')).text()).match(/state=([\w-]+)/)[1];
  assert.equal((await go(`/setup/done?code=other&state=${await start()}`)).status, 403);
  assert.deepEqual(env.kept, {});
  assert.equal((await go(`/setup/done?code=mine&state=forged`)).status, 400);
  assert.equal((await go(`/setup/done?code=mine&state=${await start()}`)).to, 'https://github.com/apps/exilex2-tracker/installations/new');
  assert.ok(!env.kept.app.includes('PRIVATE'));
  assert.equal((await go('/setup')).status, 404);
  assert.equal((await go('/setup/done?code=mine&state=x')).status, 404);
});

test('the page talks to nobody but this site', () => {
  assert.match(page, /connect-src 'self';/);
  assert.doesNotMatch(page, /api\.github\.com|raw\.githubusercontent|ehco/i);
});
