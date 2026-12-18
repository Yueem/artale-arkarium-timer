# 🐉 Artale 阿卡伊農突襲計時器

給 Artale 玩家使用的阿卡伊農招式倒數工具。**看到 Boss 出招後按一次對應鍵，就會立即開始倒數。下一次看到同一招再按一次，倒數會從完整秒數重新開始。**

[📦 下載 Windows 桌面版](../../releases/latest) · [🌐 下載舊版免安裝 HTML](../../releases/tag/v1.0.1)

## 🖥️ Windows 桌面版

1. 到 [GitHub Releases](../../releases/latest) 下載 `Artale-Arkarium-Desktop-Setup-2.0.0.exe`。
2. 執行安裝檔並選擇資料夾，再從開始功能表開啟 **Artale Arkarium Desktop**。需要 Windows 10／11 和 .NET Framework 4.8 或更新版本。
3. 保持計時器執行。切回遊戲或將計時器最小化後，仍可用全域快捷鍵開始或重啟倒數。點「浮動視窗」可開啟獨立置頂小視窗。

| 快捷鍵模式 | 使用方式 |
| :-- | :-- |
| 全域 F1–F6（預設） | 直接按 F1–F6，即使焦點在遊戲視窗。已註冊的按鍵會由計時器接收。 |
| 全域 Ctrl＋Shift＋F1–F6 | 用組合鍵操作計時器，讓遊戲可繼續使用單獨的 F1–F6。 |
| 僅在計時器內 | 把焦點切到主畫面或浮窗，再按 F1–F6。 |

如果 Windows 顯示某個按鍵已被占用，可改用另一種模式或點擊招式卡片。F7、F12、Pause 可在計時器取得焦點時使用。桌面版透過 Windows 中文語音播報，優先選用繁體中文語音。沒有相容的中文語音時會播放提示音。

查看 [Windows 桌面程式](desktop/Program.cs) 與 [倒數邏輯](desktop/TimerState.cs)。

## 🖼️ 網頁版畫面

![阿卡伊農計時器主畫面，包含角色主視覺、Boss 階段與六張招式倒數卡片](docs/timer.png)

<img src="docs/floating-window.png" alt="精簡浮動計時器，顯示閃電剩 9 秒並標記即將來臨" width="385">

## 📦 網頁版安裝與啟動

1. 到 [網頁版 v1.0.1](../../releases/tag/v1.0.1) 下載 `Artale-Arkarium-Timer-Setup-1.0.1.exe`。
2. 執行安裝檔，在「選擇安裝位置」指定資料夾。預設使用目前帳戶的本機應用程式資料夾，無需管理員權限。
3. 從 Windows 開始功能表點選 **Artale Arkarium Timer**，計時器會在預設瀏覽器開啟。解除安裝時，請使用 Windows 的「已安裝的應用程式」。

想直接使用時，也可從同一個 Release 下載 `artale-arkarium-timer.html`，雙擊在瀏覽器中開啟。計時器可離線使用。

## ⌨️ 招式快捷鍵

| 按鍵 | 招式 | 完整倒數 |
| :-- | :-- | --: |
| `F1` | 🌀 魅惑 | 90 秒 |
| `F2` | ⚡ 閃電 | 30 秒 |
| `F3` | 🐍 白蛇 | 150 秒 |
| `F4` | 🛡️ 反盾停手 | 110 秒 |
| `F5` | ✨ 聖盾施放（活屍） | 120 秒 |
| `F6` | 👹 小怪 | 180 秒 |

點擊招式卡片也能立即開始或重啟倒數。桌面版支援全域快捷鍵。網頁版快捷鍵需要計時器或浮動視窗取得焦點。

## 🔔 功能說明

- **語音提醒** │ 每輪倒數剩 10 秒時播報招式名稱一次。可用「試聽」確認語音，也能隨時關閉。瀏覽器語音播放失敗時，計時器會嘗試播放提示音。
- **浮動視窗** │ 點右上角「浮動視窗」，在小視窗查看與操作同步的倒數。支援文件子母畫面的瀏覽器可置頂，其餘瀏覽器會使用一般彈出視窗。
- **階段切換** │ Boss 血量降到 50% 時，按 `F7` 或點「切換階段」手動標記第二階段。
- **重置與停止** │ 按 `F12` 或點「全部重置」可將招式恢復成待啟動狀態。按 `Pause` 可停止進行中的倒數。
- **等待出招** │ 倒數到零後會顯示「等待實際出招」。看到 Boss 施放招式後，再按一次對應鍵開始下一輪。

## 💻 程式碼與打包

桌面版使用 C# 與 WinForms。安裝 .NET SDK、.NET Framework 4.8 Developer Pack 和含繁體中文語系的 NSIS 3 後，可在專案根目錄執行：

```powershell
dotnet build desktop/Artale.Desktop.csproj -c Release
makensis -WX -DVERSION=2.0.0 installer/desktop.nsi
```

下方是網頁版的程式碼與打包方式。

計時器由 [單一 HTML 檔](index.html) 提供，內含 CSS、JavaScript 和角色圖片。以下是鍵盤和點擊共用的重啟邏輯。每次觸發時，程式會以當下時間重設截止時間和本輪的提醒狀態。

```js
function start(index) {
  unlockAudio();
  const skill = skills[index];
  Object.assign(skill, {
    deadline: Date.now() + skill.seconds * 1000,
    remaining: skill.seconds,
    state: 'running',
    warned: false
  });
  drawTimers();
}
```

使用含繁體中文語系的 NSIS 3，從專案根目錄編譯 [Windows 安裝設定](installer/setup.nsi)。

```sh
makensis -WX -DVERSION=1.0.1 installer/setup.nsi
```

產物 `Artale-Arkarium-Timer-Setup-1.0.1.exe` 位於專案根目錄。角色圖示可另存為 [PNG](assets/arkarium-icon.png) 或 [Windows ICO](assets/arkarium-icon.ico)。

<sub>玩家製作的非官方工具。角色圖示由提供的阿卡伊農圖片改製。</sub>
