# 實作提示詞（.NET Framework 4.8.1，AutoCAD 2022+）

你是一位熟悉 AutoCAD .NET API 的 C# 開發者。請以 **.NET Framework 4.8.1** 為目標框架，針對 **AutoCAD 2022** 建置一個外掛 DLL，實作下列功能。不要簡化或擴規；遇到未定義處，採用本文預設並在程式內以 `// TODO:` 標記可擴充點。此版僅命令列互動，不做 GUI（日後再接 Ribbon/Palette）。

## 專案設定
- **TargetFramework**：.NET Framework **4.8.1**
- **Platform Target**：x64
- **參考**：`acdbmgd.dll`, `acmgd.dll`, `AcCoreMgd.dll`（以 AutoCAD 2022 安裝目錄為準；`Copy Local=false`）
- **命名空間**：`{NAMESPACE}`（例如 `RL.Tools.AreaBO`）
- **組件名稱**：`{ASSEMBLY_NAME}`（例如 `RL.AreaBO.dll`）
- **命令名稱**：`{COMMAND_NAME}`（例如 `RL_AREA_BO`），以 `[CommandMethod]` 暴露
- **部署**：以 `NETLOAD` 載入；程式碼內不要使用 `SendStringToExecute` 觸發 BOUNDARY 指令（除非作為備援）

## 目標功能（對應 v1.0）
實作一個連續型指令：使用者每次點選「種子點」，系統用 **BOUNDARY（BO）邏輯**偵測邊界、轉 **REGION** 計算面積與周長，**輸出封閉 Polyline**，並在圖上放置**兩行**標註文字；失敗時以**圓圈**標示疑似問題區域並提供詳細診斷訊息。

## 關鍵技術要求

### 1) 邊界取得（BO）
- 優先使用 **`Editor.TraceBoundary`** 或等效 API（如有 `BoundaryOptions/BoundaryCreationOptions`，`IslandDetection=Normal`）。
- **搜尋範圍＝目前畫面可見物件**：
  - 取得當前視窗範圍（`Editor.GetCurrentView()`），以視窗外框建立選集（Window/Crossing）作為 boundary set。
  - 僅納入圖層「非關閉、非凍結」且「非鎖定」的實體；略過 **Xref**、影像/遮罩、註記類（文字、標註、引線、表格、填充）、不可見線型等。
  - **允許幾何**：`Line`, `Arc`, `Circle`, `Polyline`, `Ellipse`, `Spline`。其餘忽略。
- **共平面**：僅在當前 UCS 平面上處理；不做自動投影或 Z 改動。若檢出非共平面資料介入，視為診斷警告（見 #7）。

### 2) 島洞 / 周長規則
- **Island Detection 預設固定為 Normal**（支援外框與洞）。
- **面積模式**：每次點選讓使用者選擇「扣洞（淨面積）」或「不扣洞」。 
- **周長模式**：此版預設僅外框周長；程式中預留切換至「外框＋洞總周長」的 `TODO` 鉤子。

### 3) REGION 計算與 Polyline 輸出
- 將邊界曲線集合轉為 `Region`（`Region.CreateFromCurves` 或等效），以取得面積。
- **REGION 僅作計算**，完成後**不保留**。
- 圖上輸出為**封閉 Polyline**：
  - 為 `Polyline/圓/橢圓/樣條/弧線`等實體提供 `CurveToClosedPolyline(Curve c, Tolerance tol)`：
    - 能保留弧段就用 bulge；
    - 橢圓與 Spline **多段化**（公差可依相對誤差 ≤ 0.1% 或固定細分）。
    - 確保 `Closed=true`，並統一方向（例如外框 CW、洞 CCW 或反之）。
  - 存在多洞：**外框一條、多個洞各一條**封閉 Polyline 全部寫入圖上。

### 4) 單位與精度
- 指令啟動時詢問圖紙單位 `mm/cm`，內部統一換算為 **公尺（m）**後進行面積/周長計算與顯示。
- 數值採 **四捨五入到小數 2 位**。
- 單位字樣：面積 `m2`（不用 m²），周長 `m`。

### 5) 連續點選（即點即顯示）
- 啟動後進入迴圈：每次
  1) 詢問本次面積模式（`扣洞/不扣洞`，帶入**上次選擇**）
  2) 以種子點執行邊界偵測 → 轉 REGION → 計算面積/周長
  3) 輸出封閉 Polyline
  4) 產生並放置標註文字
  5) 等候下一點；**ESC 結束**
- 全流程包在 **`Document.StartUndoMark()` / `EndUndoMark()`**（或等效）中，確保一次操作可整體復原。
- 正確使用 `using (doc.LockDocument())` 與 `Transaction`。

### 6) 標註文字（兩行、指定圖層）
- 放置位置優先序：A **邊界質心**（若落在洞內或不適合，嘗試略偏移）→ B 使用者選點 → C 固定偏移避讓。
- 內容格式（**兩行**）：
  - 第 1 行：`[編號]_[A]{AreaRounded}[m2]`
  - 第 2 行：`[編號]_[P]{PerimeterRounded}[m]`
- 建議使用 `MText`，對齊中置；**圖層**：`"RL01_SL_SN_[TXT]"`（不存在自動建立；**顏色：黃**）。
- 問答參數（均**記憶上次**）：
  - 字高：**250 / 25**
  - 旋轉：**0° / 90°**
  - 編號：預帶「**上次編號＋1**」，允許覆寫；提供布林「自動連號」開關。
- 將提示字串集中於常數類別，便於國際化。

### 7) 診斷與錯誤回報（詳細、畫圓圈）
- 當邊界偵測或 REGION 失敗：
  - 在疑似問題點位**畫圓（`Circle`）**（可多處），半徑以視窗比例或固定大小（例：100）；集中到診斷圖層（如 `RL-DIAG`，自動建立，顏色紅）。
  - 命令列輸出可操作的中文訊息：
    - 「Boundary not closed near (x,y). Gap≈d。已以圓圈標示，請檢查端點延伸/修剪。」
    - 「偵測到非共平面物件介入（Layer=..., ObjId=...）。請投影至同一平面或排除。」
- 封裝為 `Diagnose_Report(...)`，並實作「端點距離掃描」：在 boundary set 中找出**距離小於門檻**的未相接端點對，作為疑似缺口位置畫圓。門檻值可為 1–10 圖面單位（常數化）。

### 8) 擴充鉤子（此版不含 GUI）
- Gap 容差修補（自動延伸/修剪/虛線補縫）
- 周長模式切換（外框 vs 外框＋洞）
- 彙總表／CSV／JSON 輸出
- XData 寫回（Area/Perimeter/Unit/Timestamp）
- 幾何變更偵測與重新計算
- Ribbon/Palette UI（**日後**轉 WPF，屆時改 target `net481-windows` 並參考 `PresentationFramework`）

### 9) 狀態保存
- 至少於**記憶體層級**保存「單位、字高、旋轉、上次編號、面積模式、是否自動連號」等設定（靜態欄位）。
- 可選：保存至 **Named Object Dictionary（XRecord）** 或登錄機碼（擇一；以類別封裝）。

### 10) 程式架構建議（模組化）
- `BoundaryService`：可見物件集建立、`TraceBoundary` 包裝、Island=Normal
- `RegionService`：曲線 → `Region`、面積計算
- `CurveUtils`：長度計算、`CurveToClosedPolyline`（bulge、多段化公差）
- `LabelService`：質心求取、放置點決策、MText 生成、圖層確保
- `DiagnosticsService`：異常判斷、端點距離掃描、畫圓、訊息
- `Units`：mm/cm/m ↔ m 換算、四捨五入 2 位
- `StateStore`：保存「上次設定」
- `Commands`：指令入口、連續迴圈、Undo 群組

## 互動文案（需落實為 `Editor` 提示）
- 啟動：`{COMMAND_NAME}`
- 單位：`Select drawing unit [mm/cm/m] <{lastUnit}>:`
- 面積模式：`Area mode [扣洞/不扣洞] <{lastAreaMode}>:`
- 字高：`Text height [250/25] <{lastTextHeight}>:`
- 旋轉：`Text rotation [0/90] <{lastRotation}>:`
- 編號：`Label number <{lastNumber+1}>:`
- 種子點：`Pick a point inside the space (ESC to finish):`
- 診斷例：`Boundary not closed near (x,y). Gap≈{d}. A helper circle was drawn on layer RL-DIAG.`

## 產出與交付
1. **完整 C# 原始碼**（多檔案、清楚註解；可直接編譯為 .NET Framework 4.8.1 DLL）。
2. **建置說明**：
   - 參考檔設置（AutoCAD 2022 路徑）、`Copy Local=false`、x64、Debug/Release。
   - 如何 `NETLOAD`、如何執行 `{COMMAND_NAME}`。
3. **使用說明**：逐步示範（含多次點選）、各提示預設值如何記憶。
4. **測試案例（≥6）**：
   - 無洞矩形、單洞矩形、多洞不規則、含 Spline、非共平面干擾、邊界缺口（應畫圓）。
   - 列出各案例的預期面積/周長、輸出多段線條數、兩行標註樣例。
5. **限制與風險**：
   - Spline/橢圓多段化誤差、公差選擇；極小縫隙對邊界偵測的影響；可見範圍判定；非共平面偵測策略等。
6. **TODO 清單**：標出擴充鉤子（Gap 修補、周長模式切換、匯出、XData、重算、Ribbon）。

## 驗收標準（節選）
- 每次點選能產生：**封閉 Polyline（外框＋洞各一條）＋兩行標註**。
- **數值**以 m / m2 顯示，**四捨五入 2 位**；單位字樣符合規格（`m`, `m2`）。
- 失敗時**畫圓圈**於疑似缺口/問題點，並輸出**中文**診斷訊息。
- 設定（單位/字高/旋轉/面積模式/編號）能記憶上次值（本工作階段）。
- 整個指令流程可被單一步驟 **UNDO** 還原。

---

> 請依此提示完成：C# .NET Framework 4.8.1 AutoCAD 2022 外掛原始碼、建置與使用說明、測試案例、限制與 TODO。程式中不得省略「以圓圈標示問題區域」與「兩行標註格式」，Island Detection 預設必須為 **Normal**。
