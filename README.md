# 🐉 Artale 阿卡伊農突襲計時器

在遊戲中看到阿卡伊農出招，**按一次對應鍵就開始倒數，下次出招再按同一鍵就從完整秒數重新倒數**。Windows 桌面版可在遊戲取得焦點時接收全域快捷鍵，並用置頂浮窗同步顯示倒數。

**[⬇️ 下載 Windows 桌面版 v2.4.11（EXE）](https://raw.githubusercontent.com/Yueem/artale-arkarium-timer/v2.4.11/downloads/Artale-Arkarium-Desktop-Setup-2.4.11.exe)** · [📋 發行說明](../../releases/tag/v2.4.11)

阿卡伊農插圖是主視窗的背景，從右下方延伸到半透明的計時卡片後方。縮放視窗時，插圖會保留原比例。

![阿卡伊農主視窗背景設計示意圖](assets/desktop-main-background-preview.png)

## 🪟 置頂浮窗（Windows 桌面版）

1. 在主視窗點「浮動視窗」。
2. 用浮窗控制列顯示目前版型的按鈕開啟選單，切換 **橫排**（1 列）、**豎排**（1 欄）或 **雙欄**。
3. 拖曳旁邊的滑桿調整不透明度。`100%` 為完全不透明，最低可調至 `30%`。滑桿內會顯示目前百分比。用 Tab 聚焦滑桿後，可用方向鍵調整。關閉浮窗時會儲存版型和不透明度。
4. 拖曳四邊改變寬高，或拖曳任一角做斜向縮放。右下角也有專用把手。

橫排與雙欄的排版、透明度與「操作」都在卡片上方，豎排的控制列在卡片下方。三種版型都省略浮窗標題和倒數數量。使用控制列的拖曳把手移動浮窗，或點控制列右側的關閉按鈕。縮到最小時，雙欄的關閉按鈕仍固定在右上角。控制列貼齊招式卡片，卡片會分配浮窗的剩餘高度。調整浮窗大小時，招式名稱、秒數、快捷鍵和控制列文字會隨之縮放。

主視窗每張招式卡片右上角的眼睛可切換該招式是否顯示於浮窗。浮窗會重新排列卡片並記住選擇。雙欄最後一列只有一張卡片時，它會填滿該列。隱藏的招式仍會計時、發出提醒，也可照常使用快捷鍵。可在主視窗重新開啟任何招式的眼睛。

浮窗縮到最小仍可顯示所選的計時卡片。八個計時器全開時，橫排最小寬度約 626 px（Windows 顯示縮放 100%）。橫排將大秒數與小快捷鍵上下排列，縮放時也保持比例。窄版的部分招式及狀態使用簡稱。豎排最小寬度約為 210 px。雙欄與豎排的卡片左側上排顯示圖示與招式名，下排顯示快捷鍵。放大的倒數秒數靠右，獨占卡片右半部。控制列在窄窗中可分成兩行，拖曳把手與關閉按鈕維持在控制列右側。浮窗卡片省略「倒數中」、「待出招」與「待啟動」，保留秒數與快捷鍵。橫排也會量測完整的招式文字並在需要時縮小字級，避免顯示成「魅…」。浮窗以「活屍」顯示招式簡稱。全部重置與停止可在「操作」選單找到。

## 📦 安裝與啟動

1. 下載並執行 `Artale-Arkarium-Desktop-Setup-2.4.11.exe`，依安裝精靈選擇資料夾。
2. 在安裝完成頁保留「建立桌面捷徑」的勾選，即可從桌面開啟 **Artale Arkarium Desktop**。也可從開始功能表啟動。需要 Windows 10／11 與 .NET Framework 4.8 或更新版本。
3. 確認畫面顯示全域快捷鍵已啟用，再切回遊戲。可以將計時器最小化，或點「浮動視窗」保留置頂的小視窗。主視窗和浮窗都可拖曳邊緣調整大小，也可拖曳右下角把手斜向縮放。縮放時兩個視窗都會重繪圓角外框。

## ⌨️ 招式快捷鍵

新安裝預設使用 **F1–F8 全域快捷鍵**。即使遊戲視窗在前景，也能按下對應鍵開始或重啟倒數。同一個按鍵可同時在遊戲中施放技能，以及在計時器開始倒數。

1. 點主視窗的「按鍵設定」。支援的按鍵會分行顯示在對話框上方。點選要修改的招式。
2. 按下想用的完整按鍵或組合鍵，例如 `Ctrl＋Shift＋F1`。支援英數字、數字鍵盤、F 鍵、Insert、Delete、Home、End、Page Up、Page Down 和方向鍵，也可搭配 Ctrl、Alt、Shift。
3. 按「儲存」。主視窗和浮窗會同步顯示新按鍵，下次開啟也會沿用。按「恢復預設」可回到 F1–F8。

升級會保留各招式已儲存的按鍵。若習慣舊版自動加上的 Ctrl＋Shift，請在「按鍵設定」錄入完整組合鍵。`F7` 對應鍋蓋，`F8` 對應煙霧彈。如果舊設定已使用 `F8`，煙霧彈會使用下一個可用的功能鍵。`F12` 與 `Pause` 仍在計時器取得焦點時使用。

每個計時器招式仍須使用不同的快捷鍵。按住同一鍵只會觸發一次，放開再按即可重啟。

| 按鍵 | 招式 | 完整倒數 |
| --- | --- | ---: |
| `F1` | <img src="assets/skills/f1.png" alt="" width="34" height="34"> 魅惑 | 90 秒 |
| `F2` | <img src="assets/skills/f2.png" alt="" width="34" height="34"> 閃電 | 30 秒 |
| `F3` | <img src="assets/skills/f3.png" alt="" width="34" height="34"> 白蛇 | 150 秒 |
| `F4` | <img src="assets/skills/f4.png" alt="" width="34" height="34"> 反盾停手 | 110 秒 |
| `F5` | <img src="assets/skills/f5.png" alt="" width="34" height="34"> 活屍（聖盾釋放） | 120 秒 |
| `F6` | <img src="assets/skills/f6.png" alt="" width="34" height="34"> 異界的祭祀 | 180 秒 |
| `F7` | <img src="assets/skills/f7.png" alt="" width="34" height="34"> 鍋蓋（主教 Buff） | 60 秒 |
| `F8` | <img src="assets/skills/f8.png" alt="" width="34" height="34"> 煙霧彈 | 60 秒 |

## 🔔 倒數提醒與浮窗

- **顏色提醒**　剩 10 秒時秒數反色。剩 5 秒開始閃爍，最後 2 秒加快；深底和亮底交替時都會顯示秒數。

- **語音播報**　每輪剩 10 秒時播報一次，依招式念出「魅惑十秒」、「閃電十秒」、「白蛇十秒」、「反盾十秒」、「活屍十秒」或「小怪十秒」。同時有多招到達提醒時間時，會依序念出各招。按「試聽」會播放「魅惑十秒」。沒有相容語音時會播放提示音。
- **第二次播報**　一般招式剩 **2 秒**時念「魅惑出現」、「閃電出現」、「白蛇出現」、「活屍出現」或「小怪出現」。反盾剩 **3 秒**時念「反盾停手」。每招每輪播報一次，歸零與手動停止時不會額外播報。
- **置頂浮窗**　與主視窗共用倒數，可以直接在小視窗點擊招式卡片。
- **手動校準**　倒數歸零後顯示「等待實際出招」。等 Boss 放招後再按同一鍵，開始下一輪。
- **重置與停止**　計時器取得焦點時，按 `F12` 重置全部招式，按 `Pause` 停止倒數。
- **主教 Buff**　看到鍋蓋施放時按 `F7` 開始 60 秒倒數，再按一次就重啟。倒數歸零才會播報一次「翔哥鍋蓋」。
- **煙霧彈**　施放時按 `F8` 或點卡片開始 60 秒倒數，再按一次可重啟。剩 10 秒播報「煙霧十秒」，剩 2 秒播報「煙霧消失」，秒數會在最後 5 秒閃爍。主視窗與浮窗使用原圖標，並將外框修成圓角。

## 🧭 使用方式與常見問題

1. **第一次出招**　看到 Boss 放招後，按一次對應鍵或點一下卡片。每招各自倒數，可以同時啟動多招。
2. **再次出招**　等到實際看到同一招，再按同一鍵做下一輪校準。倒數到零會停在等待狀態。
3. **切到遊戲**　桌面版可開啟置頂浮窗，再切回遊戲測試全域快捷鍵。可在「按鍵設定」輸入與遊戲技能相同的按鍵，或設定獨立組合鍵。
4. **提醒聽不到**　先按「試聽」，確認系統音量與中文語音設定。桌面版找不到可用的中文語音時會使用提示音。

## 💻 桌面版原始碼與打包

桌面版使用 C# 和 WinForms。

| 路徑 | 用途 |
| --- | --- |
| [desktop/Program.cs](desktop/Program.cs) | 主視窗、浮窗控制項、透明度與全域按鍵 |
| [desktop/CardLayout.cs](desktop/CardLayout.cs) | 卡片在不同視窗尺寸與 DPI 下的版面 |
| [desktop/OverlayLayout.cs](desktop/OverlayLayout.cs) | 浮窗三種版型與縮放尺寸 |
| [desktop/OverlayControls.cs](desktop/OverlayControls.cs) | 浮窗深色選單、透明度滑桿與鍵盤操作 |
| [desktop/TimerState.cs](desktop/TimerState.cs) | 招式秒數、剩餘時間與 10 秒提醒判定 |
| [desktop/Hotkeys.cs](desktop/Hotkeys.cs) | 按鍵設定、組合鍵與重複檢查 |
| [desktop/RawKeyboard.cs](desktop/RawKeyboard.cs) | Windows Raw Input 背景按鍵、組合鍵與按住防重複 |
| [assets/skills](assets/skills) | 依 F1 至 F8 編號的招式圖示 |
| [installer/desktop.nsi](installer/desktop.nsi) | NSIS 安裝、桌面捷徑與解除安裝 |

每次按鍵和點擊卡片都會呼叫同一個入口，使用同一份計時狀態更新主視窗與浮窗。

```csharp
public void StartSkill(int index)
{
    State.Skills[index].Start(clock.ElapsedMilliseconds);
    RefreshBoth();
}
```

[全域快捷鍵](desktop/RawKeyboard.cs)使用 Windows Raw Input 接收背景按鍵，遊戲仍能收到自己的鍵盤輸入。計時器只在按下符合設定的按鍵時開始倒數。

```csharp
Keys key = keyboard.ReadPress(message.LParam);
int index = editingHotkeys ? -1 : SkillForShortcut(key);
if (index >= 0) StartSkill(index);
```

浮窗滑桿的值是百分比，`ApplyOpacity` 會轉成 WinForms 使用的 0–1 不透明度。

```csharp
private void ApplyOpacity() => Opacity = transparency.Value / 100.0;
```

安裝 .NET SDK、.NET Framework 4.8 Developer Pack 與含繁體中文語系的 NSIS 3 後，在專案根目錄執行以下指令。

```powershell
dotnet build desktop/Artale.Desktop.csproj -c Release
makensis -WX -DVERSION=2.4.11 installer/desktop.nsi
```

安裝檔 `Artale-Arkarium-Desktop-Setup-2.4.11.exe` 會產生在專案根目錄。角色圖示可另存為 [PNG](assets/arkarium-icon.png) 或 [ICO](assets/arkarium-icon.ico)。

<sub>玩家製作的非官方工具。角色圖示由提供的阿卡伊農圖片改製。F5 與 F7 使用提供的原始圖示，外框外的灰底已清理為透明。</sub>
