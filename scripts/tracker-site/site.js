// The task tracker as a web site for the members of the private repository.
// People sign in with GitHub. Every request for data goes to GitHub with the visitor's own token, and that token reaches only what both the
// visitor and the GitHub App may read. So GitHub itself decides who sees the tasks, and nothing here can read the repository alone.
const OWNER = 'TheEvilLarry', REPO = OWNER + '/ExileX2', API = 'https://api.github.com';
const enc = new TextEncoder(), dec = new TextDecoder();
const b64 = bytes => btoa(String.fromCharCode(...bytes)).replaceAll('+', '-').replaceAll('/', '_').replaceAll('=', '');
const unb64 = text => Uint8Array.from(atob(text.replaceAll('-', '+').replaceAll('_', '/')), c => c.charCodeAt(0));
const random = () => b64(crypto.getRandomValues(new Uint8Array(24)));
const cookie = (name, value, age) => `__Host-${name}=${value}; Path=/; Secure; HttpOnly; SameSite=Lax; Max-Age=${age}`;
const headers = token => ({ Accept: 'application/vnd.github+json', 'User-Agent': 'exilex2-tracker', ...(token && { Authorization: 'Bearer ' + token }) });

function cookies(request) {
  return Object.fromEntries((request.headers.get('Cookie') || '').split(/;\s*/).filter(Boolean).map(part => {
    const at = part.indexOf('=');
    return [part.slice(0, at), part.slice(at + 1)];
  }));
}

function html(body, status = 200, more = []) {
  const answer = new Response(body, { status, headers: {
    'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff', 'Referrer-Policy': 'no-referrer',
    'Content-Security-Policy': "default-src 'none'; connect-src 'self'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; form-action https://github.com; base-uri 'none'; frame-ancestors 'none'" } });
  for (const line of more) answer.headers.append('Set-Cookie', line);
  return answer;
}

function go(where, more = []) {
  const answer = new Response(null, { status: 302, headers: { Location: where, 'Cache-Control': 'no-store' } });
  for (const line of more) answer.headers.append('Set-Cookie', line);
  return answer;
}

const small = (title, text, action) => `<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>ExileX2 tracker</title>
<style>body{margin:0;min-height:100vh;display:grid;place-items:center;background:#101819;color:#e8efec;font:16px/1.6 system-ui,sans-serif}main{max-width:30rem;padding:2rem;text-align:center}
h1{font:400 2.4rem Georgia,serif;margin:0 0 .5rem}a,button{display:inline-block;margin-top:1rem;padding:.7rem 1.2rem;border:0;border-radius:6px;background:#ecc58b;color:#152526;font:600 1rem system-ui;text-decoration:none;cursor:pointer}</style>
<main><h1>${title}</h1><p>${text}</p>${action}</main>`;
// The part behind # never reaches a server, so the page keeps it while its visitor signs in.
const keep = "<script>if(location.hash)sessionStorage.setItem('task',location.hash)</script>";
const signIn = small('ExileX2 tracker', 'For members of the project. Sign in with the GitHub account that was invited.', '<a href="/login">Sign in with GitHub</a>' + keep);

async function key(app) {
  return crypto.subtle.importKey('raw', await crypto.subtle.digest('SHA-256', enc.encode('session ' + app.secret)), 'AES-GCM', false, ['encrypt', 'decrypt']);
}

async function seal(app, token, until) {
  const iv = crypto.getRandomValues(new Uint8Array(12));
  const body = await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, await key(app), enc.encode(JSON.stringify({ token, until })));
  return b64(iv) + '.' + b64(new Uint8Array(body));
}

async function open(app, text) {
  try {
    const [iv, body] = text.split('.').map(unb64);
    const { token, until } = JSON.parse(dec.decode(await crypto.subtle.decrypt({ name: 'AES-GCM', iv }, await key(app), body)));
    return until > Date.now() ? token : null;
  } catch {
    return null;
  }
}

function manifest(origin) {
  return { name: 'ExileX2 tracker', url: origin, redirect_url: origin + '/setup/done', callback_urls: [origin + '/callback'], setup_url: origin,
    hook_attributes: { url: origin + '/none', active: false },
    // Public only means that members other than the owner may sign in with it. It never opens the repository to them.
    public: true, default_permissions: { metadata: 'read', contents: 'read', issues: 'read', pull_requests: 'read' } };
}

export function site(page) {
  return async (request, env) => {
    const url = new URL(request.url), jar = cookies(request), app = await env.APP.get('app', 'json');
    if (request.method !== 'GET') return new Response(null, { status: 405 });
    if (url.pathname === '/setup' && !app) {
      const state = random(), value = JSON.stringify(manifest(url.origin)).replaceAll('&', '&amp;').replaceAll('"', '&quot;').replaceAll('<', '&lt;');
      return html(small('One-time setup', `Creates the GitHub App for the sign-in. Only ${OWNER} can finish this.`,
        `<form action="https://github.com/settings/apps/new?state=${state}" method="post"><input type="hidden" name="manifest" value="${value}"><button>Create the GitHub App</button></form>`),
        200, [cookie('setup', state, 3600)]);
    }
    if (url.pathname === '/setup/done' && !app) {
      const code = url.searchParams.get('code') || '';
      if (!jar['__Host-setup'] || jar['__Host-setup'] !== url.searchParams.get('state') || !/^[\w-]+$/.test(code)) return html(small('That did not work', 'Open /setup again.', ''), 400);
      const made = await fetch(`${API}/app-manifests/${code}/conversions`, { method: 'POST', headers: headers() });
      const data = made.ok ? await made.json() : null;
      if (data?.owner?.login !== OWNER) return html(small('That did not work', `The app has to belong to ${OWNER}. Open /setup again.`, ''), 403);
      await env.APP.put('app', JSON.stringify({ id: data.client_id, secret: data.client_secret }));   // the app's private key is not kept: nothing here needs it
      return go(data.html_url + '/installations/new', [cookie('setup', '', 0)]);
    }
    if (!app) return html(small('ExileX2 tracker', 'Not set up yet.', ''), 503);
    if (url.pathname === '/login') {
      const state = random(), to = new URL('https://github.com/login/oauth/authorize');
      to.search = new URLSearchParams({ client_id: app.id, redirect_uri: url.origin + '/callback', state });
      return go(to.href, [cookie('state', state, 600)]);
    }
    if (url.pathname === '/callback') {
      if (!jar['__Host-state'] || jar['__Host-state'] !== url.searchParams.get('state')) return html(small('Please try again', 'The sign-in took too long or was opened twice.', '<a href="/login">Sign in with GitHub</a>'), 400);
      const answer = await fetch('https://github.com/login/oauth/access_token', { method: 'POST', headers: { ...headers(), Accept: 'application/json' },
        body: new URLSearchParams({ client_id: app.id, client_secret: app.secret, code: url.searchParams.get('code') || '', redirect_uri: url.origin + '/callback' }) });
      const got = answer.ok ? await answer.json() : {};
      if (!got.access_token) return html(small('Please try again', 'GitHub did not confirm the sign-in.', '<a href="/login">Sign in with GitHub</a>'), 400, [cookie('state', '', 0)]);
      const may = await fetch(`${API}/repos/${REPO}/contents/Agents/roadmap/tasks.json?ref=main`, { method: 'HEAD', headers: headers(got.access_token) });
      if (!may.ok) return html(small('No access', 'This GitHub account is not a member of ExileX2, or its invitation is not accepted yet.', `<a href="https://github.com/${REPO}/invitations">See my invitation</a>`),
        403, [cookie('state', '', 0), cookie('session', '', 0), cookie('known', '', 0)]);
      const life = Math.min(got.expires_in || 28800, 28800);
      return go('/', [cookie('state', '', 0), cookie('session', await seal(app, got.access_token, Date.now() + life * 1000), life), cookie('known', '1', 15552000)]);
    }
    const token = jar['__Host-session'] ? await open(app, jar['__Host-session']) : null;
    if (url.pathname === '/') return token ? html(page) : html(signIn + (jar['__Host-known'] ? "<script>location.replace('/login')</script>" : ''));
    if (url.pathname === '/logout') return go('/', [cookie('session', '', 0), cookie('known', '', 0)]);
    const number = url.searchParams.get('page') || '1';
    const path = url.pathname === '/api/tasks' ? 'contents/Agents/roadmap/tasks.json?ref=main'
      : url.pathname === '/api/issues' && /^\d{1,3}$/.test(number) ? 'issues?state=open&sort=created&direction=asc&per_page=100&page=' + number : null;
    if (!path) return new Response(null, { status: 404 });
    if (!token) return new Response('{}', { status: 401 });
    const answer = await fetch(`${API}/repos/${REPO}/${path}`, { headers: { ...headers(token), ...(url.pathname === '/api/tasks' && { Accept: 'application/vnd.github.raw+json' }) } });
    return new Response(answer.ok ? answer.body : '{}', { status: answer.ok ? 200 : [401, 403, 404].includes(answer.status) ? 401 : 502,
      headers: { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store', 'X-Content-Type-Options': 'nosniff' } });
  };
}
