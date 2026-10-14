# WeChat Xiaobing 0.0.10 Startup CDN Repair Task

## Goal

Repair the 0.0.9 startup 404 by versioning the complete WeChat startup/CDN contract as 0.0.10, without uploading to CDN, WeChat, or SVN.

## Root Cause

- Uploaded `game.js` declared `DATA_FILE_MD5=1cdb98ed66892cdd` and `CODE_FILE_MD5=0d41dfde12b1fe71` under the 0.0.9 CDN root.
- The corresponding root data and wasm objects both returned HTTP 404. The CDN contained older 0.0.9 data/wasm hashes that did not match the uploaded code.
- The previous 20/20 gate checked only 18 Addressables bundles plus catalog JSON/hash. It did not derive and test the two startup object keys from `game.js`.

## Scope

- Safe isolated 0.0.10 Addressables prepass and WeChat Player build.
- Complete startup gate: `game.js` data/wasm, embedded settings/catalog, remote catalog/hash, and all 18 bundles.
- Full 24-object manual CDN ZIP plus an optional 6-upload + 18 server-copy package.
- No CDN/WeChat upload, review submission, publication, or SVN commit.

## Success Criteria

- Version and CDN prefix are 0.0.10.
- `game.js`-derived data/wasm files exist locally and are included in the delivery package.
- Embedded/remote settings and catalogs contain only the new v0.0.10 URL.
- 18 bundles close against the catalog; unchanged bundles are identified by SHA256.
- Build steps exclude CDNUpload/Deploy; persistent project settings are restored.
