# ILLGAMES 瑙掕壊鏂囦欢澶规祻瑙堝櫒 / Card Folder Browser for ILLGAMES

涓?ILLGAMES 鍥涙娓告垙鎻愪緵**娓告垙鍐呰鑹?鏈嶈瀛愭枃浠跺す娴忚**鐨?BepInEx IL2CPP 鎻掍欢锛?**Aicomi锛圓C锛夈€丄manatsuLocation锛圓L锛夈€丠oneyCome锛圚C锛夈€丼amabakeScramble锛圫VS锛?*銆?
鍥涙娓告垙鍘熺増鍙兘璇诲彇 `UserData/chara/{female,male}` 涓?`coordinate/{female,male}` 鏍圭洰褰曚笅鐨勫崱鐗囷紝鏀惧湪瀛愭枃浠跺す閲岀殑瑙掕壊涓嶄細鍑虹幇鍦ㄥ垪琛ㄤ腑銆傛湰鎻掍欢琛ヤ笂杩欎竴鑳藉姏銆?
> 杩欐槸绗笁鏂规彃浠讹紝涓庢父鎴忓畼鏂规棤鍏炽€傚熀浜?IL2CPP + BepInEx 6锛坆e 鐗堟湰锛夈€?
---

## 涓枃

### 鍔熻兘
- **Ctrl+R** 鍦ㄤ换浣曞満鏅墦寮€/鍏抽棴鏂囦欢澶圭獥鍙ｏ紙蹇嵎閿彲鍦ㄩ厤缃腑淇敼锛夈€?- 鎸夊垎绫绘祻瑙堝瓙鏂囦欢澶癸細`瑙掕壊-濂砢銆乣瑙掕壊-鐢穈銆乣鏈嶈-濂砢銆乣鏈嶈-鐢穈銆?- 閫変腑鏌愪釜瀛愭枃浠跺す鍚庯紝瑙掕壊鍒楄〃鍙樉绀鸿鏂囦欢澶瑰唴鐨勫崱鐗囷紱閫?`(鍏ㄩ儴 / all)` 鎭㈠鏁翠釜鐩綍銆?- 銆屾墦寮€ / Open銆嶇敤璧勬簮绠＄悊鍣ㄥ畾浣嶅綋鍓嶆枃浠跺す銆?- 绐楀彛鍙嫋鍔ㄦ爣棰樻爮绉诲姩锛屾嫋鍙充笅瑙?`鈼 璋冩暣澶у皬銆?- 涓嫳鍙岃鐣岄潰銆?
### 浣跨敤鏂规硶
1. 纭娓告垙宸插畨瑁?**BepInEx 6锛圛L2CPP, be 鐗堟湰锛?*銆?2. 浠?[Releases](../../releases) 涓嬭浇瀵瑰簲娓告垙鐨?dll銆?3. 鏀捐繘娓告垙鐨?`BepInEx/plugins` 鐩綍銆?4. 鍚姩娓告垙锛岃繘鍏ヤ换鎰忛€夎鑹茬晫闈紝鎸?**Ctrl+R** 鎵撳紑绐楀彛銆?
### 閰嶇疆
棣栨杩愯鍚庣敓鎴?`BepInEx/config/` 涓嬪搴旈厤缃枃浠讹細
- `Enabled`锛氭€诲紑鍏炽€?- `Toggle window hotkey`锛氬紑鍏崇獥鍙ｇ殑蹇嵎閿紝榛樿 `Ctrl+R`銆?
### 鍘熺悊
1. Hook `Il2CppSystem.IO.Directory.GetFiles`锛氫粎褰撻€夋嫨浜嗗瓙鏂囦欢澶规椂锛屾妸鎵弿鑼冨洿鏀逛负閫掑綊骞跺湪缁撴灉涓彧淇濈暀璇ュ瓙鏂囦欢澶瑰唴鐨勬枃浠讹紱鏈€夋嫨鏃跺畬鍏ㄩ€忎紶锛屼繚鎸佸師鐗堣涓轰笌鍚姩鎬ц兘銆?2. 鐢ㄧ嫭绔?IMGUI 绐楀彛鍒楀嚭瀛愭枃浠跺す骞惰褰曢€夋嫨锛堢獥鍙ｆ寕鍦?BepInEx 鐨?Plugin 缁勪欢涓婏紝璺ㄥ満鏅湁鏁堬級銆?3. 绐楀彛鍧愭爣鎸?`Screen/1080` 鐨?HiDPI 缂╂斁鐭╅樀鎹㈢畻锛岄€傞厤闈?16:9 鍒嗚鲸鐜囥€?
### 缂栬瘧
闇€瑕?.NET SDK 6+ 涓庣綉缁滐紙棣栨浼氭媺鍙栧悇娓告垙鐨?IllusionLibs 鍖咃紝浣撶Н杈冨ぇ锛夈€?```bash
dotnet build src/AC_FolderBrowser/AC_FolderBrowser.csproj -c Release
```
杈撳嚭鍦?`src/<椤圭洰>/bin/Release/net6.0/`銆?
### 鑷磋阿
- IL2CPP/BepInEx 宸ョ▼缁撴瀯鍙傝€?[y0soro/ILL_Plugins](https://github.com/y0soro/ILL_Plugins)銆?- 绋嬪簭闆嗘潵鑷?[IllusionMods NuGet](https://pkgs.dev.azure.com/IllusionMods)銆?
### 璁稿彲
GPL-3.0銆?
---

## English

A BepInEx **IL2CPP** plugin that adds **in-game subfolder browsing** for character and coordinate cards in four ILLGAMES titles:
**Aicomi (AC), AmanatsuLocation (AL), HoneyCome (HC), SamabakeScramble (SVS)**.

Vanilla games only read cards from the root of `UserData/chara/{female,male}` and `coordinate/{female,male}`; cards placed in subfolders never show up. This plugin adds that.

> Third-party plugin, not affiliated with the games. Built for IL2CPP + BepInEx 6 (be build).

### Features
- **Ctrl+R** toggles the folder window in any scene (hotkey configurable).
- Browse subfolders per category: `Chara Female`, `Chara Male`, `Coord Female`, `Coord Male`.
- Selecting a subfolder filters the card list to that folder; `(all)` restores the full directory.
- **Open** reveals the current folder in Explorer.
- Drag the title bar to move; drag the bottom-right `鈼 grip to resize.
- Bilingual (Chinese / English) UI.

### Installation
1. Make sure **BepInEx 6 (IL2CPP, be build)** is installed for your game.
2. Download the dll for your game from [Releases](../../releases).
3. Drop it into `BepInEx/plugins`.
4. Start the game, open any character selection screen, press **Ctrl+R**.

### Configuration
A config file is generated under `BepInEx/config/`:
- `Enabled` 鈥?master switch.
- `Toggle window hotkey` 鈥?default `Ctrl+R`.

### How it works
1. Hooks `Il2CppSystem.IO.Directory.GetFiles`: only when a subfolder is selected does it scan recursively and keep just that folder's files. With no selection it passes through unchanged, preserving vanilla behavior and startup speed.
2. A standalone IMGUI window lists subfolders and stores the selection (attached to the BepInEx plugin component so it survives scene changes).
3. Window rects are converted through the `Screen/1080` HiDPI scale matrix, so non-16:9 resolutions (e.g. 2560x1600) stay on-screen.

### Building
Requires .NET SDK 6+ and network access (first restore pulls large per-game IllusionLibs packages).
```bash
dotnet build src/AC_FolderBrowser/AC_FolderBrowser.csproj -c Release
```
Output goes to `src/<project>/bin/Release/net6.0/`.

### Credits
- IL2CPP/BepInEx project layout inspired by [y0soro/ILL_Plugins](https://github.com/y0soro/ILL_Plugins).
- Assemblies from [IllusionMods NuGet](https://pkgs.dev.azure.com/IllusionMods).

### License
GPL-3.0.

