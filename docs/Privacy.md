English | [简体中文](./Privacy.zh-CN.md)

# Privacy Policy

All data acquired and generated during your use of Starward-N is stored exclusively on your personal device. Starward-N does not collect personal information, does not contain advertising or analytics SDKs, and does not upload game accounts, login tokens, or game records.

## Data kept locally

- Launcher settings and game installation paths
- Game accounts and login tokens, kept in the local database
- Gacha records, screenshots, game time, and account records
- Download logs and caches

## Network requests

- Version check: reads release metadata from the GitHub branch `update-release-metadata`
- Changelog: reads `CHANGELOG.md` from the `changelog` branch, GitHub raw first and jsdelivr as fallback
- Game installation and updates: requests the official game CDNs of miHoYo, Hypergryph, Manjuu, and Yostar, as the official launchers do
- Third-party account records: only the endpoints of the corresponding official services

Update packages and game icons are downloaded from the resource site `resource.ax-server.top` and the official CDNs. No personal data is sent to these endpoints beyond what the request itself requires.
