# URL Protocol

Other software or websites can use the `starward://` URL protocol to call some features of Starward-N. The protocol is registered only when the user enables this feature in the settings page.

## Registration

- Registry key: `HKCU\Software\Classes\Starward`
- The protocol is registered per user and is removed when the feature is disabled.

## Available features

`game_biz` is the game region identifier. The accepted values are defined in [GameBiz.cs](https://github.com/CaiBai-Fish/Starward/blob/main/src/Starward.Core/GameBiz.cs).

The URL protocol supports both the miHoYo PC games and the third-party games added in Starward-N.

| game_biz (string) | Description                             |
| ----------------- | --------------------------------------- |
| hk4e_cn           | Genshin Impact (Mainland China)         |
| hk4e_global       | Genshin Impact (Global)                 |
| hk4e_bilibili     | Genshin Impact (Bilibili)               |
| hkrpg_cn          | Star Rail (Mainland China)              |
| hkrpg_global      | Star Rail (Global)                      |
| hkrpg_bilibili    | Star Rail (Bilibili)                    |
| bh3_cn            | Honkai 3rd (Mainland China)             |
| bh3_global        | Honkai 3rd (Global)                     |
| nap_cn            | Zenless Zone Zero (Mainland China)      |
| nap_global        | Zenless Zone Zero (Global)              |
| nap_bilibili      | Zenless Zone Zero (Bilibili)            |
| arknights_cn      | Arknights (Mainland China)              |
| arknights_global  | Arknights (Yostar, Global)              |
| endfield_cn       | Arknights: Endfield (Mainland China)    |
| endfield_global   | Arknights: Endfield (Global)            |
| azurpromilia_cn   | Azur Promilia (Mainland China)          |
| azurpromilia_jp   | Azur Promilia (Japan, Yostar)           |
| azurpromilia_global | Azur Promilia (Global, JIMI)          |
| azurpromilia_kr   | Azur Promilia (Korea, Nexon)            |
| silverpalace_cn   | Silver Palace (Mainland China)          |
| silverpalace_global | Silver Palace (Global, Elementa)      |


### Start game

```
starward://startgame/{game_biz}?install_path={install_path}
```

**Acceptable query arguments**

| Key          | Type               | Description                              |
| ------------ | ------------------ | ---------------------------------------- |
| install_path | `string` (Optional) | Folder full path of the game executable. |


### Record playtime

```
starward://playtime/{game_biz}?pid={pid}
```

**Acceptable query arguments**

| Key | Type              | Description                     |
| --- | ----------------- | ------------------------------- |
| pid | `int` (Optional)  | Game process ID.                |

If `pid` is omitted, Starward-N looks for the game process by its executable name for up to about 30 seconds.
