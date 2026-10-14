# Shared WeChat OpenID function

Deployment target: existing SCF `numberbattle-wechat-login`, Guangzhou/default, Nodejs18.15 Event function, handler `index.main`. Deploy only `index.js`; no dependencies or credential files. Root coordinates deployment, trigger configuration and independently verified HTTPS URL. Never infer that this local implementation is deployed.

POST JSON `{ "appId": "wx...", "code": "wx.login temporary code" }`. API proxy response HTTP 200 JSON `{ "success": true, "appid": "wx...", "openid": "..." }`. Errors use HTTP 400/405/413/500/502/503/504 and fixed `{ "success": false, "error": "..." }`. No CORS wildcard, response caching, session key, union ID, credential or raw upstream message is exposed. Native `wx.request` does not require browser CORS. Register verified endpoint origin as request legal domain, never the management API or credentials. HTTPS and certificate validation remain enabled.

| Product | Authoritative appId | Secret environment variable | Optional legacy variant |
|---|---|---|---|
| 脆皮攻坚战 | wx4d6062397df765c0 | WX_APP_SECRET_CUIPI | cuipi |
| 小兵闯列国 | wx5cefe41aeab223dc | WX_APP_SECRET_XIAOBINGCLG | xiaobingclg |
| 小兵攻坚战 | wxa0fa3d9adafd5eea | WX_APP_SECRET_XBGJ | xbgj or xiaobing |
| 步步过险关 | wx1e40d5c4672b1012 | WX_APP_SECRET_BUBU | bubu |
| 天穹防线 | wx875db20ecac366b9 | WX_APP_SECRET_TIANQIONG | tianqiong |
| 攻城小分队 | wx4acbd76678156d21 | WX_APP_SECRET_GONGCHENG | gongcheng |
| 一齐冲 | wx2ae6ef6b52a007d8 | WX_APP_SECRET_YIQICHONG | yiqichong |
| 阵前对决 | wx879a5d90c8a4c94b | WX_APP_SECRET_ZHENQIAN | zhenqian |
| 向着最强出发 | wx7386ffedabfcb4d0 | WX_APP_SECRET_SHOUXIN | shouxin |
| 谁能站上顶峰 | wx56ffd5735d49973a | WX_APP_SECRET_DINGFENG | dingfeng |
| 强者的试炼 | wx6fa25d2079a71097 | WX_APP_SECRET_SHILIAN | shilian |

2026-09-24 local source repair: client/bridge/server now agree on eleven products. This edit does not deploy the function or configure its environment. Before release verify the deployed handler plus each product's own environment variable, request legal domain, new client package and real OpenID response. Missing own secret returns APP_NOT_CONFIGURED without borrowing any other product's secret.

2026-09-15: Yiqichong handler and its own WX_APP_SECRET_YIQICHONG deployed to the existing service. GetFunction readback is Active with exact code and all environment values matching; prior seven environment entries preserved. Public HTTPS rejects unknown AppIDs and routes Yiqichong to WeChat (deliberately invalid diagnostic code returns WECHAT_LOGIN_REJECTED). Real device wx.login/OpenID and DataNexus acceptance remain release gates. Receipt: production/tasks/yiqichong-2026-09-15/CLOUD_DEPLOYMENT.md.

Keep existing WX_APP_SECRET_XIAOBING untouched for rollback; populate WX_APP_SECRET_XBGJ with the matching existing 小兵攻坚战 secret. New handler intentionally never falls back to another env. Each secret is the product's own WeChat AppSecret, never Tencent Cloud SecretKey, DataNexus key, or client-bundled value. New client supplies appId only; legacy variant-only input is supported, and any supplied appId/variant disagreement is rejected before network access. Object prototype property names are not valid variants.

Security boundaries: 2 KiB input, exact eleven-app allowlist, fixed upstream api.weixin.qq.com with validated TLS and no redirect following, 5-second wall-clock deadline, 8 KiB upstream cap, generic errors and no handler logging. The public HTTPS entry needs cloud-side throttling/quotas; source package cannot enforce a distributed request limit. wx.login codes are authenticated/exchanged by WeChat, but this endpoint alone is not an authorization token for other game services. Do not automatically retry/reuse a code after successful consumption; client obtains a fresh code. No persistent player data or token caching is introduced.

Offline validation: `node --test server/wechat-login/index.test.cjs`. Tests substitute HTTPS and synthetic credentials; no actual game login or cloud mutation. Manual release gates remain correct trigger proxy envelope, HTTPS/domain allowlist, fresh device wx.login, response AppID/OpenID validation and DataNexus backend acceptance for each product. Deploy readback plus tests do not prove real-user acceptance.
