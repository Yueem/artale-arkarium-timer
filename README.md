# 🐉 Artale 阿卡伊農突襲計時器

Artale 阿卡伊農突襲的 Windows 桌面計時工具，內建六個 Boss 招式，以及主教鍋蓋、煙霧彈、毒霧和炎靈地獄。按一下快捷鍵或卡片即可啟動對應計時器。

**[⬇️ 下載 Windows 安裝檔 v2.4.26（EXE）](https://raw.githubusercontent.com/Yueem/artale-arkarium-timer/v2.4.26/downloads/Artale-Arkarium-Desktop-Setup-2.4.26.exe)** · [📋 發行說明](https://github.com/Yueem/artale-arkarium-timer/releases/tag/v2.4.26)

需要 **Windows 10／11** 與 **.NET Framework 4.8 或更新版本**。

**v2.4.26 新功能**　置頂浮窗可用滑動開關顯示 BOSS 出招順序。提示區只顯示招式圖示和箭頭，會配合橫排、豎排或雙欄切換方向。

## 🖼️ 主視窗示意圖

阿卡伊農插圖從右下方延伸至主視窗背景，計時卡片疊在插圖上方。縮放視窗時，插圖會保留原比例。下圖為背景設計示意，正式版第三列先顯示炎靈地獄，最後是毒霧。

[![主視窗設計示意圖，顯示阿卡伊農背景、計時卡片與語音提醒控制](assets/desktop-main-background-preview.png)](assets/desktop-main-background-preview.png)

## 📦 安裝與快速開始

安裝精靈的各頁採用阿卡伊農背景，搭配高對比文字和自繪圓角按鈕。金橘色進度條顯示實際安裝進度。

1. 執行下載的 EXE。進入選擇路徑頁即可直接輸入資料夾，或按「瀏覽」選擇。
2. 在安裝完成頁可勾選「建立桌面捷徑」。完成後從捷徑或開始功能表開啟 **Artale Arkarium Desktop**。
3. 看到 Boss 出招或隊友施放技能時，按下預設快捷鍵 `F1`–`F10`，也可以點擊對應卡片。全域快捷鍵啟用後，遊戲視窗在前景時也能操作。
4. 想在遊戲旁查看倒數時，點「浮動視窗」即可開啟置頂浮窗。主視窗可縮到工作列。
5. 想在浮窗看到出招順序時，把控制列的小開關往右滑，再確認提醒。

## 🪟 置頂浮窗

### 🎛️ 浮窗控制列圖解

![橫排浮窗示意。上方依序標示版型、透明度、編輯、出招順序開關、移動和關閉。下方標示出招圖示列和縮放角落。](assets/overlay-controls-guide.png)

| 圖中標記 | 功能 | 操作方式 |
| --- | --- | --- |
| ① ▾ | 切換版型 | 點下拉選單，在橫排、豎排與雙欄之間切換。 |
| ② ━●─ | 背景不透明度 | 拖曳滑桿調整 30%–100%。選取滑桿後也可用方向鍵調整。 |
| ③ ✏️ | 編輯卡片順序 | 點「編輯」，長按卡片再拖到虛線框標示的位置。按「完成」或 `Esc` 離開編輯。 |
| ④ ◉ | 出招順序開關 | 往右滑或點擊開啟，確認提示後顯示預計順序。往左滑或再點一次關閉。 |
| ⑤ ⋮⋮ | 移動浮窗 | 按住拖曳把手，移動整個浮窗。 |
| ⑥ × | 關閉浮窗 | 點右側的 ×，可從主視窗的「浮動視窗」按鈕再次開啟。 |
| ⑦ → | 預計出招順序 | 沿箭頭方向閱讀招式圖示，橘色框標示第一順位。 |
| ⑧ ↘ | 縮放浮窗 | 拖曳視窗四邊或角落，卡片文字會隨空間調整。 |

👁️ **選擇顯示的招式**　從主視窗卡片右上角的眼睛按鈕切換。卡片隱藏後仍會倒數、播報並接收快捷鍵。

### 📐 三種浮窗版型

| 版型 | 卡片與控制列 |
| --- | --- |
| **橫排** | 卡片排成一列，秒數在快捷鍵上方，控制列在頂端。 |
| **豎排** | 卡片排成一欄，右半部顯示大秒數，左下顯示快捷鍵，控制列在底端。 |
| **雙欄** | 卡片排成兩欄，右半部顯示大秒數，左下顯示快捷鍵，控制列在頂端。最後一列只有一張卡片時會填滿該列。 |

- **排序與編輯提示**　橘色提示條與小幅擺動的技能圖示會標示編輯模式。拖曳時其他卡片會滑動讓位。放開即可儲存，拖到浮窗外放開則取消。三種版型各自記住順序。
- **透明度與尺寸**　調整背景不透明度時，秒數、招式名稱和按鍵文字仍清晰可讀。版型與不透明度會在關閉浮窗時儲存。Windows 顯示縮放為 100%、十張卡片全開且關閉出招順序時，橫排最小寬約 776 px，豎排約 210 px。
- **⌨️ 重置或停止**　按 `F12` 全域重置，或點主視窗的「全部重置」。計時器取得焦點時可按 `Pause` 停止倒數。

## 🔮 BOSS 出招順序參考

出招順序預設關閉。每次開啟都會先顯示提醒，請以遊戲畫面的實際出招為準。

### 浮窗圖示提示

1. 在主視窗開啟「浮動視窗」，將控制列的出招順序開關**往右滑**或直接點擊。
2. 確認提醒後，已啟動倒數的 BOSS 招式會依預計順序顯示。橘色框標示第一順位。
3. 將開關**往左滑**或再點一次即可關閉，浮窗會收回提示區的空間。

| 浮窗版型 | 提示區位置 | 閱讀方向 |
| --- | --- | --- |
| 橫排 | 計時卡片下方 | 由左到右 |
| 豎排 | 計時卡片右側 | 由上到下 |
| 雙欄 | 計時卡片下方 | 由左到右 |

**橫向圖示示例**　<img src="assets/skills/f3.png" alt="白蛇" width="24" height="24"> → <img src="assets/skills/f1.png" alt="魅惑" width="24" height="24"> → <img src="assets/skills/f2.png" alt="閃電" width="24" height="24">

### 獨立順序視窗

在主視窗按「出招順序」，確認後可開啟置頂視窗，查看招式名稱、剩餘秒數及「待確認」狀態。

### 排序規則

- 已啟動計時的 BOSS 招式依預計歸零時間由早到晚排列。
- 相差 **3 秒內**的招式會依 **反盾 → 小怪 → 白蛇 → 魅惑 → 活屍 → 閃電** 排列。每組的 3 秒從該組最早歸零的招式算起。
- 歸零的招式會留在順序裡。看到實際出招後，按對應快捷鍵重新計時，該招便會按新時間重新排列。

## ⌨️ 招式快捷鍵

計時器與遊戲可共用同一個按鍵。例如把遊戲的煙霧彈和計時器的煙霧彈都設成 `C`，在遊戲中按 `C` 就會同時送出遊戲指令和啟動倒數。計時器以按鍵時間開始計時。

1. 點主視窗的「按鍵設定」。上方以兩行小字說明按鍵設定。左欄顯示 F1–F5，右欄顯示 F6–F10，十個招式可在同一畫面查看。點選要修改的招式。
2. 按下想用的完整按鍵或組合鍵，例如 `Ctrl＋Shift＋F1`。支援英數字、數字鍵盤、F 鍵、Insert、Delete、Home、End、Page Up、Page Down 和方向鍵，也可搭配 Ctrl、Alt、Shift。獨立的 Delete 會顯示為 `Del`，數字鍵盤在 Num Lock 開啟時的小數點會顯示為 `Num .`。
3. 按「儲存」。主視窗和浮窗會同步顯示新按鍵，下次開啟也會沿用。按「恢復預設」可回到 F1–F10。

升級會保留已儲存的快捷鍵。如果舊設定已占用新招式的預設快捷鍵，新招式會使用下一個可用的功能鍵。

每個計時器招式仍須使用不同的快捷鍵。按住同一鍵只會觸發一次，放開再按即可重啟。

| 按鍵 | 招式 | 完整倒數 |
| --- | --- | ---: |
| `F1` | <img src="assets/skills/f1.png" alt="" width="34" height="34"> 魅惑 | 90 秒 |
| `F2` | <img src="assets/skills/f2.png" alt="" width="34" height="34"> 閃電 | 30 秒 |
| `F3` | <img src="assets/skills/f3.png" alt="" width="34" height="34"> 白蛇 | 150 秒 |
| `F4` | <img src="assets/skills/f4.png" alt="" width="34" height="34"> 反盾停手 | 110 秒 |
| `F5` | <img src="assets/skills/f5.png" alt="" width="34" height="34"> 活屍 | 120 秒 |
| `F6` | <img src="assets/skills/f6.png" alt="" width="34" height="34"> 異界的祭祀 | 180 秒 |
| `F7` | <img src="assets/skills/f7.png" alt="" width="34" height="34"> 鍋蓋（主教 Buff） | 60 秒 |
| `F8` | <img src="assets/skills/f8.png" alt="" width="34" height="34"> 煙霧彈 | 60 秒 |
| `F9` | <img src="assets/skills/f9.jpg" alt="" width="34" height="34"> 毒霧 | 每格 40 秒，最多 6 格 |
| `F10` | <img src="assets/skills/f10.jpg" alt="" width="34" height="34"> 炎靈地獄 | 15 秒 |

## 🔔 倒數提醒

| 計時器 | 語音播報時機 |
| --- | --- |
| **Boss 招式 `F1`–`F6`** | 剩 10 秒播報招式名與「十秒」，剩 2 秒播報即將出招。反盾改在剩 3 秒播報「反盾停手」。 |
| **主教鍋蓋 `F7`** | 啟動後固定倒數 60 秒，期間再次觸發鍋蓋快捷鍵或點擊卡片不會重置。歸零時播報「鍋蓋」。 |
| **煙霧彈 `F8`** | 剩 10 秒播報「煙霧十秒」，剩 2 秒播報「煙霧消失」。 |
| **毒霧 `F9`** | 每格 40 秒歸零時補回 1 格，並播報「補毒霧」。 |
| **炎靈地獄 `F10`** | 15 秒歸零時播報「炎靈地獄」。 |

在「按鍵設定」中，可用毒霧快捷鍵右側的下拉選單將庫存上限設為 1–6 格，預設 6 格，深色下拉選單會以勾選與暖色文字標示目前的數量。卡片右上角顯示剩餘可用數量。主視窗的數字位於眼睛按鈕左側。毒霧卡片文字會隨視窗尺寸縮放。每按一次會消耗 1 格並開始獨立倒數，長按只記錄一次。調低上限時，已開始的倒數會繼續，等到有可用庫存才可再新增倒數。

- **畫面提示**　F1–F8 最後 10 秒反色，最後 5 秒閃爍，最後 2 秒加快。毒霧與炎靈地獄在歸零時提醒。
- **語音設定**　可用「語音提醒」開關播報。按「試聽」可播放「魅惑十秒」。Windows 缺少相容的中文語音時，程式會播放提示音。
- **下一輪倒數**　歸零後停在等待狀態，等下一次實際出招或施放，再按對應鍵開始。
- **全域重置**　按 `F12` 重置所有倒數，遊戲在前景時也可使用。計時器取得焦點時，可按 `Pause` 停止目前倒數。

## 💻 桌面版原始碼與打包

桌面版使用 C# 和 WinForms。

| 路徑 | 用途 |
| --- | --- |
| [desktop/Program.cs](desktop/Program.cs) | 主視窗背景、浮窗控制項、透明度與全域按鍵 |
| [desktop/CardLayout.cs](desktop/CardLayout.cs) | 卡片在不同視窗尺寸與 DPI 下的版面 |
| [desktop/OverlayLayout.cs](desktop/OverlayLayout.cs) | 浮窗三種版型與縮放尺寸 |
| [desktop/OverlayControls.cs](desktop/OverlayControls.cs) | 浮窗深色選單、透明度滑桿與鍵盤操作 |
| [desktop/OverlayForecast.cs](desktop/OverlayForecast.cs) | 浮窗出招順序開關、圖示與箭頭 |
| [desktop/BossCastOrder.cs](desktop/BossCastOrder.cs) · [desktop/BossOrderWindow.cs](desktop/BossOrderWindow.cs) | BOSS 預計出招順序、三秒分組與提示窗動畫 |
| [desktop/TimerState.cs](desktop/TimerState.cs) | 招式秒數、剩餘時間與 10 秒提醒判定 |
| [desktop/Hotkeys.cs](desktop/Hotkeys.cs) | 按鍵設定、組合鍵與重複檢查 |
| [desktop/RawKeyboard.cs](desktop/RawKeyboard.cs) | Windows Raw Input 背景按鍵、組合鍵與按住防重複 |
| [assets/skills](assets/skills) | 依 F1 至 F10 編號的招式圖示 |
| [installer/desktop.nsi](installer/desktop.nsi) | NSIS 安裝、桌面捷徑與解除安裝 |
| [installer/desktop-theme.nsh](installer/desktop-theme.nsh) | 安裝精靈的背景、色彩與進度條 |
| [installer/theme/desktop-wizard-theme.c](installer/theme/desktop-wizard-theme.c) | 原生圓角按鈕的繪製與鍵盤焦點樣式 |

每次按鍵和點擊卡片都會呼叫同一個入口，使用同一份計時狀態更新主視窗與浮窗。

```csharp
public void StartSkill(int index)
{
    var skill = State.Skills[index];
    long now = clock.ElapsedMilliseconds;
    if (skill.Running && !skill.AllowsEarlyRestart) AdvanceAndSpeak(now);
    skill.Start(now);
    RefreshBoth();
}
```

[全域快捷鍵](desktop/RawKeyboard.cs)使用 Windows Raw Input 接收背景按鍵，遊戲仍能收到自己的鍵盤輸入。計時器只在按下符合設定的按鍵時開始倒數。

```csharp
Keys key = keyboard.ReadPress(message.LParam);
if (!editingHotkeys)
{
    if (key == Keys.F12) Reset();
    else
    {
        int index = SkillForShortcut(key);
        if (index >= 0) StartSkill(index);
    }
}
```

浮窗滑桿的值是百分比，`ApplyOpacity` 會轉成 WinForms 使用的 0–1 不透明度。

```csharp
private void ApplyOpacity() => Opacity = transparency.Value / 100.0;
```

安裝 .NET SDK、.NET Framework 4.8 Developer Pack 與含繁體中文語系的 NSIS 3 後，在專案根目錄執行以下指令。

```powershell
dotnet build desktop/Artale.Desktop.csproj -c Release
makensis -WX -DVERSION=2.4.26 installer/desktop.nsi
```

更新安裝精靈按鈕的 C 原始碼後，可用下列指令重新編譯內附的 32 位元 Windows DLL，再執行上方的 NSIS 打包指令。

```powershell
zig cc -target x86-windows-gnu -O2 -shared -s installer/theme/desktop-wizard-theme.c -o installer/art/desktop-wizard-theme.dll -lcomctl32 -lgdi32 -luser32
```

安裝檔 `Artale-Arkarium-Desktop-Setup-2.4.26.exe` 會產生在專案根目錄。角色圖示可另存為 [PNG](assets/arkarium-icon.png) 或 [ICO](assets/arkarium-icon.ico)。

<sub>玩家製作的非官方工具。角色圖示由提供的阿卡伊農圖片改製。F5、F7 與 F8 使用提供的原始圖示，外框外的灰底已清理為透明。</sub>
