// Node script for uploading WeChat MiniGame via miniprogram-ci.
// Usage:
//   node WeChatMiniprogramCiUploader.js --appid <appid> --projectPath <path> --privateKeyPath <path> --version <v> --desc <desc> --robot <n>
//
// Notes:
// - This file is invoked by Unity/C# BuildTool in batch mode.
// - miniprogram-ci is required (installed into a known prefix by BuildTool installer).

function getArg(name, def) {
  const i = process.argv.indexOf(name);
  if (i >= 0 && i + 1 < process.argv.length) return process.argv[i + 1];
  return def;
}

function toBool(v, def) {
  if (v === undefined || v === null || v === '') return def;
  const s = String(v).trim().toLowerCase();
  if (s === '1' || s === 'true' || s === 'yes' || s === 'y') return true;
  if (s === '0' || s === 'false' || s === 'no' || s === 'n') return false;
  return def;
}

async function main() {
  const appid = getArg('--appid', '');
  const projectPath = getArg('--projectPath', '');
  const privateKeyPath = getArg('--privateKeyPath', '');
  const version = getArg('--version', '0.0.0');
  const desc = getArg('--desc', '');
  const robot = parseInt(getArg('--robot', '0'), 10) || 0;
  const type = getArg('--type', 'miniGame');
  const es6 = toBool(getArg('--es6', '1'), true);

  if (!appid || !projectPath || !privateKeyPath) {
    console.error('Missing required args: --appid/--projectPath/--privateKeyPath');
    process.exit(2);
  }

  let ci;
  try {
    ci = require('miniprogram-ci');
  } catch (e) {
    console.error('Failed to require miniprogram-ci. Please ensure it is installed. err=' + e.message);
    process.exit(3);
  }

  const project = new ci.Project({
    appid,
    type,
    projectPath,
    privateKeyPath,
    ignores: ['node_modules/**/*']
  });

  try {
    const res = await ci.upload({
      project,
      version,
      desc,
      robot,
      setting: {
        es6
      }
    });
    console.log('Upload success.');
    if (res) console.log(JSON.stringify(res));
    process.exit(0);
  } catch (err) {
    console.error('Upload failed: ' + (err && err.message ? err.message : String(err)));
    if (err) console.error(err);
    process.exit(1);
  }
}

main();

