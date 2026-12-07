# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 專案概要

CgStairFinder 是分析「魔力寶貝 (CrossGate)」地圖檔 (`map\**\*.dat`) 找出迷宮樓梯位置的 Windows 桌面工具。
C# WinForms，目標框架 **.NET Framework 4.6**（舊式非 SDK 風格的 csproj），方案檔在 [src/CgStairFinder.sln](src/CgStairFinder.sln)。

程式碼註解、UI 文字、commit 訊息都使用**繁體中文**，新增內容請維持一致。

## 建置與執行

- 建置（會透過 vswhere 自動尋找 Visual Studio / Build Tools 的 MSBuild）：
  ```powershell
  powershell -NoProfile -ExecutionPolicy Bypass -File .vscode/build.ps1 -Configuration Debug   # 或 Release
  ```
  輸出：`src/CgStairFinder/bin/<Configuration>/CgStairFinder.exe`
- 新版 Build Tools 不再附 .NET Framework 4.6 目標套件。系統缺少時，`build.ps1` 會自動下載 NuGet 套件 `Microsoft.NETFramework.ReferenceAssemblies.net46` 到 `%LOCALAPPDATA%\CgStairFinder\refasm\`，並傳入 `TargetFrameworkRootPath` / `FrameworkPathOverride`。直接呼叫 MSBuild 時要自己帶這兩個參數。
- VS Code 偵錯：`.vscode/launch.json` 的「Debug CgStairFinder」（`type: clr`，會先執行 `build-debug` task）。Debug 組態的 `DebugType` 必須維持 `portable`，VS Code 的偵錯器才讀得到符號。
- [app.manifest](src/CgStairFinder/app.manifest) 設定 `asInvoker`，以一般權限執行即可（開啟遊戲行程只要求查詢 + 讀記憶體權限）。但遊戲若是以系統管理員身分執行，本程式也必須以系統管理員身分執行才開得了它的行程。
- 測試（MSTest，[src/CgStairFinder.Tests](src/CgStairFinder.Tests)）：
  ```powershell
  powershell -NoProfile -ExecutionPolicy Bypass -File .vscode/test.ps1                                   # 建置並執行全部測試
  powershell -NoProfile -ExecutionPolicy Bypass -File .vscode/test.ps1 -CgDir C:\path\to\bluecg           # 含實際地圖檔整合測試
  powershell -NoProfile -ExecutionPolicy Bypass -File .vscode/test.ps1 -NoBuild -Filter "TestCategory!=Integration"  # 只跑單元測試
  ```
  VS Code 可直接執行 `test` task。
  - 測試專案是 SDK 風格、target **net48**（MSTest 4 不支援 4.6）。`build.ps1` 傳給整個方案的 4.6 參考組件全域屬性，測試專案用 `TreatAsLocalProperty` 忽略，改用系統的 v4.8 參考組件。因為有 SDK 風格專案，`build.ps1` 會帶 `/restore`。
  - 不要用 `dotnet build` / `dotnet test` 建置：主專案是舊式 csproj，`Main.resx` 含圖示這類非字串資源，.NET (Core) 版 MSBuild 處理不了。`test.ps1` 用 Build Tools 的 MSBuild 建置、`vstest.console.exe` 執行。
  - 整合測試（`TestCategory=Integration`）讀取實際地圖檔，遊戲目錄由環境變數 `CGSTAIRFINDER_CGDIR`（或 `-CgDir`）指定，沒有設定時略過（Inconclusive）。
  - 主專案以 `InternalsVisibleTo` 開放 internal 給測試。不依賴 UI 的規則（方向箭頭、標題、狀態卡片文字、紀錄格式）在 `DisplayText`，組路徑規則在 `MapFileLocator.BuildMapPath` / `GetRelativeMapPath`，特徵碼比對在 `CgMemoryLayout.FromImage`，物件表解析在 `MapObjectReader.GetObjectAddress` / `Parse`，測試直接呼叫這些方法。
  - 特徵碼測試（`CgMemoryLayoutTests`）的資料是從執行中的 bluecg 讀出的實際機器碼；更新特徵碼時要一併更新。
- 沒有 lint 設定。

## 架構

偵測流程由 [Main.cs](src/CgStairFinder/Main.cs) 的 `Timer1_Tick` 驅動（每 500ms 一次），分成兩種模式：

1. **有選擇遊戲視窗**：從下拉選單選定的行程（`bluecg` / `bluehd` / `cg`）讀記憶體（`Main.ReadGameState`）
   - 讀取其他行程記憶體的 Win32 API 都集中在 [ProcessMemory.cs](src/CgStairFinder/ProcessMemory.cs)。開啟行程只要求 `PROCESS_QUERY_INFORMATION | PROCESS_VM_READ`
   - 遊戲變數的位址由 [CgMemoryLayout.cs](src/CgStairFinder/CgMemoryLayout.cs) 用**特徵碼 (AOB)** 在遊戲程式碼中搜尋，從存取變數的指令取出位址，每個行程只搜尋一次（約 10ms）
   - 地圖名稱：bluecg 為 `0x95C870`（遊戲字串固定以 **Big5** 解碼，見 [GameText.cs](src/CgStairFinder/GameText.cs)。不能用 `Encoding.Default`：它是系統字碼頁，在非繁體中文的 Windows 上會變成亂碼）
   - 玩家座標：bluecg 為 `0x95C88C`（東）/ `0x95C890`（南），為 float，要除以 64 才是格子座標
   - 目前地圖檔路徑：由三個全域變數組成，bluecg 為 a=`0x92A21C`、b=`0x961F74`、c（地圖編號）=`0x970430`。a 為 0 時是 `map\0\{c}.dat`（一般地圖，例如 `map\0\1500.dat`），否則是 `map\{a}\{b}\{c}.dat`（迷宮，例如 `map\1\3\2855.dat`）。組路徑的邏輯在 [MapFileLocator.cs](src/CgStairFinder/MapFileLocator.cs)
   - 備案：特徵碼找不到時（例如客戶端版本不同），地圖名稱和座標退回上面的固定位址；地圖檔路徑則改為掃描行程中可讀寫的私有記憶體，尋找 `map\...dat` 字串。這個方式可能抓到殘留的舊路徑，只當作備案
   - 遊戲是 32 位元行程，exe 沒有啟用 ASLR，固定載入在 `0x400000`
   - 地圖物件（NPC / 其他玩家 / 寵物 / 道具 / 寶箱）：不在地圖檔裡，由 [MapObjects.cs](src/CgStairFinder/MapObjects.cs) 的 `MapObjectReader` 從遊戲的物件表讀取（bluecg 為 `0x5991F8`，每筆 0x13C、共 1000 筆，欄位見該類別的註解，調查過程見 [docs/object-detection-research.md](docs/object-detection-research.md)）。只在小地圖顯示（不進清單與紀錄），小地圖關閉時不讀取。伺服器只送玩家附近的物件；自己的角色不在物件表裡
2. **不選擇視窗**：直接取 `<cgDir>\map` 底下最後修改的 `.dat` 檔（`Main.GetLatestMapFileState`）

找到地圖檔後：
- [CgMapData.cs](src/CgStairFinder/CgMapData.cs) 讀取整張地圖（地面 / 物件 / 旗標三層）
- [StairFinder.cs](src/CgStairFinder/StairFinder.cs)（`CgMapStairFinder.GetStairs`）從 `CgMapData` 找出樓梯；`GetTeleports` 找出傳送點（每一格各一筆，判斷規則同小地圖的 `GetCellType`）。傳送點以 `StairType.Teleport` 表示，清單與紀錄都排在樓梯後面
- [MiniMapControl.cs](src/CgStairFinder/MiniMapControl.cs) 繪製 45 度菱形視角的小地圖。每格畫成點陣圖的 1 像素，再用轉換矩陣轉成菱形。支援滑鼠滾輪以游標為中心縮放（1 ~ 16 倍）、放大後左鍵拖曳平移，卡片上方的「重設縮放」按鈕（右鍵選單也有）回到 100%；換地圖或停止偵測時維持目前的縮放倍率，不自動重設（換地圖時只把平移量限制在新地圖範圍內）
  - 小地圖是嵌在主視窗右側的控制項（在 `Main.InitMiniMap` 用程式碼加入，不在 Designer 裡）。左側控制項區塊 `Dock = Left` 固定寬度，小地圖 `Dock = Fill`；「小地圖」勾選框預設勾選，取消時隱藏小地圖並把視窗縮回窄版（`Main.SetMiniMapVisible`）
  - 地圖物件畫成依種類上色的圓點（`Theme.GetObjectColor`）加名稱小字；名稱預設在圓點上方，放不下時改放下方，都放不下就依優先順序（道具 > NPC > 玩家 > 寵物）略過；名稱不會蓋住樓梯、傳送點與自己的位置（`MiniMapControl.DrawObjectLabels`）。樓梯 / 傳送點畫在物件圓點之上
  - 點圖例中的物件種類（NPC / 玩家 / 寵物 / 道具）切換顯示（`MiniMapControl.ToggleObjectType`，圖例的點擊範圍在繪製時記錄）；樓梯、傳送點、自己一律顯示。只有讀取了物件（有選擇遊戲視窗）時才列出這列圖例。隱藏的種類記在設定檔的 `hiddenMapObjects`（存列舉名稱），切換時立即存檔
  - 右鍵選單的「最上層顯示」作用在整個主視窗：小地圖只發出 `TopMostToggleRequested` 事件，由主視窗切換

### 特徵碼 (AOB) 維護

- `bluecg.exe` 有 VMProtect 加殼，程式碼段在 exe 檔中是空的，要等遊戲執行後才會解開，所以無法直接分析 exe 檔，特徵碼只能從執行中行程的記憶體搜尋
- 特徵碼和對應的指令說明寫在 `CgMemoryLayout` 的註解裡。客戶端改版後如果特徵碼失效，要從執行中的遊戲讀出程式碼段（約 `0x401000` ~ `0x53E000`）重新反組譯：在資料區找格式字串 `%s\%d\%d\%d.dat`，從引用它的組路徑函式往回追，就能找到存放 a / b / c 的全域變數
- 這次分析只有 bluecg 版本，`bluehd` / `cg` 客戶端還沒驗證過特徵碼是否適用

### 地圖檔 (.dat) 格式

格式參考 http://cgsword.com/filesystem_graphicmap.htm#mapdat。

- 檔頭 20 bytes：offset 12 為寬（東）、offset 16 為高（南），都是 Int32
- 檔頭之後依序是三層 `width*height` 的 `ushort` 陣列：**地面層、物件層、旗標層**，索引為 `east + south * width`
- 旗標層值 `49155` (0xC003) 代表迷宮樓梯；樓梯是上樓還是下樓，要看同一格物件層的圖片編號 (gnum)，對照 `CgMapStairFinder.GetStType` 的查表
- 旗標高位元組 `0xC0` 為可通行、`0xC1` 為不可通行；低位元組 `0x0A` 為場景轉換。小地圖的判斷規則（未探索、地圖外空地、隱藏物件編號範圍等）都寫在 `CgMapData.GetCellType`
- 城鎮與迷宮的旗標層大多全是 `0xC000`，牆壁、建築、水面要看**圖片本身的通行旗標**：遊戲目錄 `bin\GraphicInfo*.bin`（含 `Puk2` / `Puk3` 資料夾，不含 `ga` / `seasonal`）每筆 40 bytes，+30 為通行旗標（0 = 障礙，其他值可通行），+36 為地圖編號（地圖檔存的就是這個編號）。讀取在 [GraphicPassability.cs](src/CgStairFinder/GraphicPassability.cs)（約 160MB，`Main.GetPassability` 在背景讀取，讀完前和讀不到時用舊規則：有物件就是障礙）
  - 地面旗標 0（護城河、水池）→ 障礙；物件旗標 0（牆、建築、雕像）→ 障礙；地毯、迷宮地上的碎石等旗標非 0 → 可通行
  - 佔多格的物件，其他格在地圖檔中標成物件 `2`（旗標 0）
  - 部分新地圖的圖片在 EX 檔中以「編號 + 200000」登錄，檔頭看不出來，`GraphicPassability.UsesOffset` 依整張地圖的命中率推測用哪一組

### 需要注意的地方

- 遊戲執行中會同時寫入地圖檔，讀檔時可能拋出 `IOException` 或 `InvalidDataException`（讀到寫一半的檔案）。`Timer1_Tick` 會刻意吞掉這兩種例外，等下一次 tick 再讀，修改時要保留這個行為。
- 每次 tick 只用 `CgMapData.Load` 讀一次地圖檔，同一份資料同時給 `CgMapStairFinder.GetStairs` 找樓梯、給 `MiniMapControl.UpdateMap` 畫小地圖。
- 介面配色集中在 [Theme.cs](src/CgStairFinder/Theme.cs)（接近 Windows 11 Fluent 樣式）：
  - 淺色 / 深色兩組 `Palette`，目前配色是 `Theme.Current`，右上角按鈕切換（`Main.ThemeButton_Click`），記在設定檔的 `darkMode`。深色模式也會用 DWM 讓標題列變深色（`Theme.ApplyTitleBar`，舊版 Windows 忽略）
  - 小地圖是固定的深色卡片（`Theme.Map*`），兩種模式共用，切換時不用重建地圖點陣圖
  - 樓梯顏色為上樓紅、下樓綠、傳送洋紅，主視窗清單和小地圖共用；清單底色 `GetStairTint` 依目前配色混色，深色模式的類型文字用 `GetStairTextColor` 調亮
  - 圖示用 Windows 內建字型（Windows 11 為 Segoe Fluent Icons，Windows 10 為 Segoe MDL2 Assets，字碼相同，見 `Theme.Glyph*`）；都沒有時按鈕只顯示文字
- 自繪控制項在 [ModernControls.cs](src/CgStairFinder/ModernControls.cs)：`ModernButton`（圓角扁平按鈕 + 圖示，`Kind` 為 Normal / Primary / Danger / Subtle）、`FlatComboBox`（扁平下拉選單）、`StatusCard`（頂部狀態卡片）。`ModernButton.Checked` 用於開關型按鈕（右上角的圖釘：維持在最上層，`Main.SetTopMost`，與小地圖右鍵選單共用狀態，記在設定檔的 `topMost`）。繪製時直接讀 `Theme.Current`，所以 `Main.ApplyTheme` 切換配色後只要重畫。
  - `FlatComboBox` 必須用 `UserPaint` 完全自行繪製本體；只在 `WM_PAINT` 之後疊畫的話，`DrawToBitmap` 等其他繪製路徑會露出系統樣式
  - 配色在 `Main.ApplyTheme` 用程式碼套用，`Main.Designer.cs` 只放版面設定，讓 Visual Studio 設計工具仍能開啟
- 樓梯類型的顯示文字定義在 [Defined.cs](src/CgStairFinder/Defined.cs)，透過 `StairType` 的 `[Description]` 由 `CgStair.Translate` 取得。主視窗清單的項目是 `StairListItem`，底色直接依 `StairType` 決定。
- 設定檔是 JSON（`CgStairFinder.json`），內容定義在 [AppSettings.cs](src/CgStairFinder/AppSettings.cs)：遊戲目錄 `cgDir`、視窗位置大小、小地圖是否開啟與寬度、最上層顯示、小地圖不顯示的物件種類。讀寫在 [SettingsStore.cs](src/CgStairFinder/SettingsStore.cs)：
  - 位置：優先放在 exe 旁邊（可攜式），exe 資料夾不能寫入時改放 `%APPDATA%\CgStairFinder\`；讀取時也依這個順序
  - 用 .NET 內建的 `DataContractJsonSerializer`（4.6 不能用 `System.Text.Json`，也不想多帶 `Newtonsoft.Json` 的 DLL）。反序列化時不會執行建構式與屬性初始值，**新增欄位的預設值要寫在 `AppSettings.SetDefaults`（`[OnDeserializing]`）**
  - 先寫暫存檔再取代；檔案損壞時備份成 `.bak` 並使用預設值
  - 舊版用 .NET ApplicationSettings 存在 `%LOCALAPPDATA%\CgStairFinder\CgStairFinder.exe_*\<版本>\user.config`（位置隨 exe 路徑與版本變動）。新設定檔不存在時，會從最新且有值的 user.config 搬移遊戲目錄
  - 遊戲目錄在選擇時立即存檔；視窗與小地圖狀態在 `Main.OnFormClosed` 存檔
- 偵測紀錄（`logs`）包含樓梯與傳送點，以地圖檔的相對路徑（例如 `map\1\3\2855.dat`）為 key，同一張地圖只保留最新一筆。不能只用檔名，因為迷宮和一般地圖可能同檔名。
- 使用者可能多開遊戲：選擇特定視窗時只讀該行程的資料，不受其他視窗影響；「不選擇視窗」取最後修改的地圖檔，多開時會在各視窗的地圖之間切換，所以多開時按開始偵測會先提醒。
- 遊戲視窗下拉選單每 2 秒自動更新（`Main.RefreshGameWindowList`，沒有「刷新」按鈕）。行程與視窗標題都沒變時不重建；偵測中與展開選單時不更新；選取規則在 `GameWindowList.ChooseSelectedIndex`（保留原本的選擇，選的遊戲關閉時改選第一個，原本沒有遊戲時自動選新開的遊戲）。
- 偵測紀錄只存在記憶體中。按「紀錄」按鈕（`Button4_Click`）會寫到暫存檔並用記事本開啟，格式在 `DisplayText.FormatDetectLogs`（每張地圖一段、每個樓梯一行）。
- 樓梯清單每次偵測都會呼叫 `Main.ShowStairs`：內容沒變時不重建，內容改變時保留捲動位置，只有換地圖才捲回最上面（使用者往下捲動時不能被拉回頂端）。
