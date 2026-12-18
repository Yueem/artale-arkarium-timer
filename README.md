# 🐉 Artale 阿卡伊農突襲計時器

在遊戲中看到阿卡伊農出招，**按一次對應鍵就開始倒數，下次出招再按同一鍵就從完整秒數重新倒數**。Windows 桌面版可在遊戲取得焦點時接收全域快捷鍵，並用置頂浮窗同步顯示倒數。

**[⬇️ 下載 Windows 桌面版 v2.3.0（EXE）](https://raw.githubusercontent.com/Yueem/artale-arkarium-timer/v2.3.0/downloads/Artale-Arkarium-Desktop-Setup-2.3.0.exe)** · [📋 發行說明](../../releases/tag/v2.3.0) · [🌐 網頁版 HTML](https://raw.githubusercontent.com/Yueem/artale-arkarium-timer/v2.3.0/index.html)

## 🪟 置頂浮窗（Windows 桌面版）

1. 在主視窗點「浮動視窗」。
2. 用浮窗底部的下拉選單切換 **橫排 6×1**（6 欄、1 列）、**豎排 1×6**（1 欄、6 列）或 **2×3**（2 欄、3 列）。
3. 拖曳旁邊的滑桿調整不透明度。`100%` 為完全不透明，最低可調至 `30%`。關閉浮窗時會儲存版型和不透明度。
4. 拖曳四邊改變寬高，或拖曳任一角做斜向縮放。右下角也有專用把手。

浮窗只顯示「活屍」簡稱。尚未開始的招式會顯示原始秒數和快捷鍵，省略「待啟動」標籤。切換階段、全部重置與停止可在「操作」選單找到。

## 📦 安裝與啟動

1. 下載並執行 `Artale-Arkarium-Desktop-Setup-2.3.0.exe`，依安裝精靈選擇資料夾。
2. 在安裝完成頁保留「建立桌面捷徑」的勾選，即可從桌面開啟 **Artale Arkarium Desktop**。也可從開始功能表啟動。需要 Windows 10／11 與 .NET Framework 4.8 或更新版本。
3. 確認畫面顯示全域快捷鍵已啟用，再切回遊戲。可以將計時器最小化，或點「浮動視窗」保留置頂的小視窗。主視窗和浮窗都可拖曳邊緣調整大小，也可拖曳右下角把手斜向縮放。

## ⌨️ 全域與自訂快捷鍵

在主視窗點「按鍵設定」，再點要修改的招式並按下新鍵。支援英數字、數字鍵盤與功能鍵，可搭配 Ctrl、Alt、Shift。按「儲存」套用，主視窗與浮窗會同步更新。設定會保留到下次啟動，按「恢復預設」可回到 F1–F6。

| 模式 | 怎麼用 |
| --- | --- |
| **全域 · 使用設定按鍵（預設）** | 切回遊戲後直接按設定的鍵。預設為 F1–F6。 |
| **全域 · 加上 Ctrl＋Shift** | 在設定的鍵上加 Ctrl＋Shift，讓遊戲可繼續使用單獨的按鍵。 |
| **僅在計時器內** | 在主視窗或浮窗取得焦點時按設定的鍵。 |

如果畫面提示按鍵已被占用，可切換快捷鍵模式，也可以直接點擊招式卡片。

| 按鍵 | 招式 | 完整倒數 |
| --- | --- | ---: |
| `F1` | <img src="assets/skills/f1.png" alt="" width="34" height="34"> 魅惑 | 90 秒 |
| `F2` | <img src="assets/skills/f2.png" alt="" width="34" height="34"> 閃電 | 30 秒 |
| `F3` | <img src="assets/skills/f3.png" alt="" width="34" height="34"> 白蛇 | 150 秒 |
| `F4` | <img src="assets/skills/f4.png" alt="" width="34" height="34"> 反盾停手 | 110 秒 |
| `F5` | <img src="assets/skills/f5.png" alt="" width="34" height="34"> 活屍（聖盾釋放） | 120 秒 |
| `F6` | <img src="assets/skills/f6.png" alt="" width="34" height="34"> 異界的祭祀 | 180 秒 |

## 🔔 倒數提醒與浮窗

- **語音播報**　每輪剩 10 秒時提醒一次。可按「試聽」確認 Windows 中文語音。沒有相容語音時會播放提示音。
- **置頂浮窗**　與主視窗共用倒數，可以直接在小視窗點擊招式卡片。
- **手動校準**　倒數歸零後顯示「等待實際出招」。等 Boss 放招後再按同一鍵，開始下一輪。
- **階段與重置**　計時器取得焦點時，按 `F7` 切換 Boss 階段、`F12` 重置全部招式、`Pause` 停止倒數。

## 🧭 使用方式與常見問題

1. **第一次出招**　看到 Boss 放招後，按一次對應鍵或點一下卡片。每招各自倒數，可以同時啟動多招。
2. **再次出招**　等到實際看到同一招，再按同一鍵做下一輪校準。倒數到零會停在等待狀態。
3. **切到遊戲**　桌面版可開啟置頂浮窗，再切回遊戲測試全域快捷鍵。如果遊戲需要使用單獨的 F 鍵，請切到 Ctrl＋Shift 模式。
4. **提醒聽不到**　先按「試聽」，確認系統音量與中文語音設定。桌面版找不到可用的中文語音時會使用提示音。

| 功能 | Windows 桌面版 | 網頁版 |
| --- | --- | --- |
| 操作範圍 | 可用全域或視窗內快捷鍵，也能自訂 | 計時器或浮窗取得焦點時按 F1–F6 |
| 浮窗 | Windows 原生置頂視窗 | 支援文件子母畫面的瀏覽器可置頂，其餘使用一般彈出視窗 |
| 語音 | Windows 的中文語音 | 瀏覽器的中文語音 |

## 💻 桌面版原始碼與打包

桌面版使用 C# 和 WinForms。網頁版將 HTML、CSS、JavaScript 與圖示整合到單一檔案，可另存後離線開啟。

| 路徑 | 用途 |
| --- | --- |
| [desktop/Program.cs](desktop/Program.cs) | 主視窗、浮窗控制項、透明度與全域按鍵 |
| [desktop/CardLayout.cs](desktop/CardLayout.cs) | 卡片在不同視窗尺寸與 DPI 下的版面 |
| [desktop/OverlayLayout.cs](desktop/OverlayLayout.cs) | 浮窗三種版型與縮放尺寸 |
| [desktop/TimerState.cs](desktop/TimerState.cs) | 招式秒數、剩餘時間與 10 秒提醒判定 |
| [desktop/Hotkeys.cs](desktop/Hotkeys.cs) | 按鍵設定、組合鍵與重複檢查 |
| [index.html](index.html) | 可獨立執行的網頁版 |
| [assets/skills](assets/skills) | 依 F1 至 F6 編號的招式圖示 |
| [installer/desktop.nsi](installer/desktop.nsi) | NSIS 安裝、桌面捷徑與解除安裝 |

每次按鍵和點擊卡片都會呼叫同一個入口，使用同一份計時狀態更新主視窗與浮窗。

```csharp
public void StartSkill(int index)
{
    State.Skills[index].Start(clock.ElapsedMilliseconds);
    RefreshBoth();
}
```

浮窗滑桿的值是百分比，`ApplyOpacity` 會轉成 WinForms 使用的 0–1 不透明度。

```csharp
private void ApplyOpacity()
{
    Opacity = transparency.Value / 100.0;
    percent.Text = $"{transparency.Value}%";
}
```

安裝 .NET SDK、.NET Framework 4.8 Developer Pack 與含繁體中文語系的 NSIS 3 後，在專案根目錄執行以下指令。

```powershell
dotnet build desktop/Artale.Desktop.csproj -c Release
makensis -WX -DVERSION=2.3.0 installer/desktop.nsi
```

安裝檔 `Artale-Arkarium-Desktop-Setup-2.3.0.exe` 會產生在專案根目錄。角色圖示可另存為 [PNG](assets/arkarium-icon.png) 或 [ICO](assets/arkarium-icon.ico)。

## 🌐 網頁版與畫面參考

新版網頁計時器可將 [單一 HTML 檔](https://raw.githubusercontent.com/Yueem/artale-arkarium-timer/v2.3.0/index.html) 另存後離線使用。網頁版快捷鍵需在計時器視窗取得焦點時使用。[網頁版原始碼](index.html)

下方為網頁版實際畫面。主畫面放大呈現圖示，浮窗以同一組招式圖示、按鍵和狀態顯示倒數。

![阿卡伊農網頁計時器，含角色主視覺、Boss 階段與六張招式卡片](docs/timer.png)

<img src="docs/floating-window.png" alt="網頁版浮動計時器顯示招式剩餘秒數" width="385">

<sub>玩家製作的非官方工具。角色圖示由提供的阿卡伊農圖片改製。</sub>
