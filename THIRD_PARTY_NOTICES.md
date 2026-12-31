# Dependencies and notices

- [Lifestream](https://github.com/NightmareXIV/Lifestream) by NightmareXIV provides teleport and world travel.
- [vnavmesh](https://github.com/awgil/ffxiv_navmesh) by awgil / veyn provides navigation and camera alignment.
- [Dalamud](https://github.com/goatcorp/Dalamud): SDK and public services, used as host-provided references. No Dalamud binary is included in the release.
- [FFXIVClientStructs](https://github.com/aers/FFXIVClientStructs): MIT, native UI / inventory type definitions accessed through the host-provided SDK assembly. No assembly or upstream implementation is vendored.
- Lumina / Lumina.Excel: host-provided game-data access. No game-data files or library binaries are redistributed.
- Noto Sans CJK: SIL Open Font License 1.1; loaded from Dalamud's own asset-font API, not bundled.
- StandardPluginTabs.cs, StandardPluginCommands.cs and StandardPluginInfo.cs are shared UI components by Roxyz0501.
- Tests/UI/Renderer.cs and the test font-host approach: reused from Roxyz0501's Gil Ledger offline verification utilities. These are test infrastructure, not external plugin runtime code.
- MarketVoyager/images/icon.png: original generated artwork, no third-party/game artwork used. Built-in image generation, subsequently resized to 512×512 for packaging. Prompt recorded in ARTWORK.md.
