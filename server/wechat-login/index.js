'use strict';

const https = require('node:https');
const APPS = new Map([
  ['wx4d6062397df765c0', { variant: 'cuipi', secretEnv: 'WX_APP_SECRET_CUIPI' }],
  ['wx5cefe41aeab223dc', { variant: 'xiaobingclg', secretEnv: 'WX_APP_SECRET_XIAOBINGCLG' }],
  ['wxa0fa3d9adafd5eea', { variant: 'xbgj', secretEnv: 'WX_APP_SECRET_XBGJ' }],
  ['wx1e40d5c4672b1012', { variant: 'bubu', secretEnv: 'WX_APP_SECRET_BUBU' }],
  ['wx875db20ecac366b9', { variant: 'tianqiong', secretEnv: 'WX_APP_SECRET_TIANQIONG' }],
  ['wx4acbd76678156d21', { variant: 'gongcheng', secretEnv: 'WX_APP_SECRET_GONGCHENG' }],
  ['wx2ae6ef6b52a007d8', { variant: 'yiqichong', secretEnv: 'WX_APP_SECRET_YIQICHONG' }],
  ['wx879a5d90c8a4c94b', { variant: 'zhenqian', secretEnv: 'WX_APP_SECRET_ZHENQIAN' }],
  ['wx7386ffedabfcb4d0', { variant: 'shouxin', secretEnv: 'WX_APP_SECRET_SHOUXIN' }],
  ['wx56ffd5735d49973a', { variant: 'dingfeng', secretEnv: 'WX_APP_SECRET_DINGFENG' }],
  ['wx6fa25d2079a71097', { variant: 'shilian', secretEnv: 'WX_APP_SECRET_SHILIAN' }]
]);
const ALIASES = new Map([...APPS].map(([id, app]) => [app.variant, id]));
// Historical deployments used xiaobing for 小兵攻坚战, never 小兵闯列国.
ALIASES.set('xiaobing', 'wxa0fa3d9adafd5eea');
const BODY_LIMIT = 2048;
const UPSTREAM_LIMIT = 8192;
const TIMEOUT_MS = 5000;

function response(statusCode, body) {
  return { isBase64Encoded: false, statusCode,
    headers: { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'no-store' },
    body: JSON.stringify(body) };
}
function failure(status, error) { return response(status, { success: false, error }); }
function problem(status, code) { const error = new Error(code); error.status = status; error.safeCode = code; return error; }

function parse(event) {
  if (!event || typeof event !== 'object' || Array.isArray(event)) throw problem(400, 'INVALID_REQUEST');
  const method = event.httpMethod || event.requestContext?.http?.method;
  if (method && method !== 'POST') throw problem(405, 'METHOD_NOT_ALLOWED');
  let body = event;
  if (Object.hasOwn(event, 'body')) {
    if (typeof event.body !== 'string') throw problem(400, 'INVALID_BODY');
    if (event.body.length > BODY_LIMIT * 2) throw problem(413, 'BODY_TOO_LARGE');
    if (event.isBase64Encoded === true && !/^(?:[A-Za-z0-9+/]{4})*(?:[A-Za-z0-9+/]{2}==|[A-Za-z0-9+/]{3}=)?$/.test(event.body)) throw problem(400, 'INVALID_BODY');
    const raw = event.isBase64Encoded === true ? Buffer.from(event.body, 'base64') : Buffer.from(event.body, 'utf8');
    if (raw.length > BODY_LIMIT) throw problem(413, 'BODY_TOO_LARGE');
    try { body = JSON.parse(raw.toString('utf8')); } catch { throw problem(400, 'INVALID_BODY'); }
  } else if (Buffer.byteLength(JSON.stringify(event), 'utf8') > BODY_LIMIT) throw problem(413, 'BODY_TOO_LARGE');
  if (!body || typeof body !== 'object' || Array.isArray(body)) throw problem(400, 'INVALID_BODY');
  const variantId = typeof body.variant === 'string' ? ALIASES.get(body.variant) : undefined;
  if (Object.hasOwn(body, 'variant') && !variantId) throw problem(400, 'UNKNOWN_VARIANT');
  const appId = body.appId === undefined ? variantId : body.appId;
  if (typeof appId !== 'string' || !APPS.has(appId)) throw problem(400, 'UNKNOWN_APP');
  if (variantId && appId !== variantId) throw problem(400, 'APP_MISMATCH');
  if (typeof body.code !== 'string' || !/^[A-Za-z0-9_-]{1,256}$/.test(body.code)) throw problem(400, 'INVALID_CODE');
  return { appId, code: body.code };
}

function exchange(appId, code, secret, transport) {
  return new Promise((resolve, reject) => {
    let request;
    let settled = false;
    const finish = (error, result) => {
      if (settled) return;
      settled = true;
      clearTimeout(timer);
      if (error) { reject(error); request?.destroy(); } else resolve(result);
    };
    // Wall clock timer also bounds DNS, TLS and a slowly streamed response.
    const timer = setTimeout(() => finish(problem(504, 'UPSTREAM_TIMEOUT')), TIMEOUT_MS);
    const query = new URLSearchParams({ appid: appId, secret, js_code: code, grant_type: 'authorization_code' });
    try {
      request = transport.get({ hostname: 'api.weixin.qq.com', port: 443,
        path: '/sns/jscode2session?' + query.toString(), method: 'GET', rejectUnauthorized: true,
        headers: { Accept: 'application/json' } }, incoming => {
        if (incoming.statusCode !== 200) { incoming.resume(); finish(problem(502, 'UPSTREAM_UNAVAILABLE')); return; }
        const chunks = [];
        let length = 0;
        incoming.on('data', chunk => {
          length += Buffer.byteLength(chunk);
          if (length > UPSTREAM_LIMIT) { finish(problem(502, 'UPSTREAM_INVALID')); incoming.destroy(); return; }
          chunks.push(Buffer.from(chunk));
        });
        incoming.on('error', () => finish(problem(502, 'UPSTREAM_UNAVAILABLE')));
        incoming.on('aborted', () => finish(problem(502, 'UPSTREAM_UNAVAILABLE')));
        incoming.on('end', () => {
          if (settled) return;
          let data;
          try { data = JSON.parse(Buffer.concat(chunks).toString('utf8')); } catch { finish(problem(502, 'UPSTREAM_INVALID')); return; }
          if (!data || typeof data !== 'object' || Array.isArray(data)) { finish(problem(502, 'UPSTREAM_INVALID')); return; }
          if (data.errcode && data.errcode !== 0) { finish(problem(502, 'WECHAT_LOGIN_REJECTED')); return; }
          if (typeof data.openid !== 'string' || !/^[A-Za-z0-9_-]{16,128}$/.test(data.openid)) { finish(problem(502, 'UPSTREAM_INVALID')); return; }
          // Explicit allowlist: never return session_key, unionid, errmsg, code or secret.
          finish(null, { success: true, appid: appId, openid: data.openid });
        });
      });
      request.on('error', () => finish(problem(502, 'UPSTREAM_UNAVAILABLE')));
    } catch { finish(problem(502, 'UPSTREAM_UNAVAILABLE')); }
  });
}

function createHandler({ env = process.env, transport = https } = {}) {
  return async event => {
    try {
      const { appId, code } = parse(event);
      const secret = env[APPS.get(appId).secretEnv];
      if (typeof secret !== 'string' || !/^[a-fA-F0-9]{32}$/.test(secret)) return failure(503, 'APP_NOT_CONFIGURED');
      return response(200, await exchange(appId, code, secret, transport));
    } catch (error) {
      // Fixed local codes only: no raw exception messages, URLs, identity or credential logs.
      return failure(error.safeCode ? error.status : 500, error.safeCode || 'INTERNAL_ERROR');
    }
  };
}

exports.main = createHandler();
exports.createHandler = createHandler;
