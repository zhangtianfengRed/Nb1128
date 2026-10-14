const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const workspaceRoot = path.resolve(__dirname, "..", "..", "..");
const sourcePath = path.join(
  workspaceRoot,
  "Client",
  "Assets",
  "P8SDK",
  "Scripts",
  "p8sdk-tt-2.0.33.js",
);
const generatedPath = path.join(
  workspaceRoot,
  "Client",
  "BuildInputs",
  "P8SdkDerived",
  "p8sdk-tt-2.0.33.js",
);

function createUniversalStub() {
  const target = function universalStub() {};
  let proxy;
  proxy = new Proxy(target, {
    get(_target, property) {
      if (property === "then") return undefined;
      if (property === Symbol.toPrimitive) return () => 0;
      if (property === "toJSON") return () => ({});
      return proxy;
    },
    set() {
      return true;
    },
    apply() {
      return proxy;
    },
    construct() {
      return proxy;
    },
  });
  return proxy;
}

function evaluateSdk(filePath) {
  const code = fs.readFileSync(filePath, "utf8");
  const stub = createUniversalStub();
  const silentConsole = Object.freeze({
    log() {},
    info() {},
    warn() {},
    error() {},
    debug() {},
  });
  const window = { tt: stub };
  const sandbox = {
    window,
    tt: stub,
    wx: stub,
    document: stub,
    navigator: stub,
    location: stub,
    localStorage: stub,
    gotoObj: {},
    systemValues: {},
    XMLHttpRequest: stub,
    WebSocket: stub,
    console: silentConsole,
    setTimeout: () => 1,
    clearTimeout() {},
    setInterval: () => 1,
    clearInterval() {},
  };
  sandbox.globalThis = sandbox;
  vm.createContext(sandbox, { name: path.basename(filePath) });
  vm.runInContext(code, sandbox, { filename: filePath, timeout: 10000 });

  assert.ok(window.P8SDK, `${filePath} did not expose window.P8SDK`);
  assert.ok(window.P8LogSDK, `${filePath} did not expose window.P8LogSDK`);
  const versionMatch = code.match(/sdkVersion\s*:\s*["']([^"']+)["']/);
  assert.ok(versionMatch, `${filePath} did not contain sdkVersion`);
  return {
    version: versionMatch[1],
    p8SdkKeys: Object.keys(window.P8SDK).sort(),
    p8LogSdkKeys: Object.keys(window.P8LogSDK).sort(),
  };
}

function findFiles(root, basename) {
  const matches = [];
  for (const entry of fs.readdirSync(root, { withFileTypes: true })) {
    const fullPath = path.join(root, entry.name);
    if (entry.isDirectory()) matches.push(...findFiles(fullPath, basename));
    else if (entry.name === basename) matches.push(fullPath);
  }
  return matches;
}

assert.equal(path.basename(generatedPath), path.basename(sourcePath));
const officialScanMatches = findFiles(
  path.join(workspaceRoot, "Client", "Assets", "P8SDK"),
  path.basename(sourcePath),
);
assert.deepEqual(
  officialScanMatches.map((value) => path.resolve(value)),
  [path.resolve(sourcePath)],
  "Official P8SDKInitialize recursive Assets/P8SDK scan must see only the vendor source.",
);
const source = evaluateSdk(sourcePath);
const generated = evaluateSdk(generatedPath);
assert.equal(generated.version, source.version, "SDK version changed");
assert.deepEqual(generated.p8SdkKeys, source.p8SdkKeys, "window.P8SDK API keys changed");
assert.deepEqual(
  generated.p8LogSdkKeys,
  source.p8LogSdkKeys,
  "window.P8LogSDK API keys changed",
);

console.log(
  JSON.stringify({
    result: "PASS",
    version: generated.version,
    p8SdkKeyCount: generated.p8SdkKeys.length,
    p8LogSdkKeyCount: generated.p8LogSdkKeys.length,
    officialAssetsScanCount: officialScanMatches.length,
    sourceBytes: fs.statSync(sourcePath).size,
    generatedBytes: fs.statSync(generatedPath).size,
  }),
);
