# 潮汐尋寶：三島遠征

俯視角 2D 尋寶與戰鬥遊戲原型。玩家探索島嶼、使用金屬探測器找寶藏、對抗草叢中的怪物，並前往後續島嶼挑戰 Boss。

## 開啟專案

1. 使用 Unity Hub 加入本資料夾。
2. 建議使用 Unity Editor `6000.6.6f1`。
3. 等 Unity Package Manager 安裝 `Packages/manifest.json` 中的套件。
4. 開啟 `Assets/_Game/Scenes/Island.unity`，按 Play 開始遊玩。

## 操作

- `W A S D`：移動
- 滑鼠右鍵：挖掘
- 滑鼠左鍵：鏟擊；取得魚叉後遠距離射擊
- `Shift`：閃避
- `R`：重新開始

## 專案結構

- `Assets/_Game/Scripts`：遊戲邏輯
- `Assets/_Game/Prefabs`：遊戲物件 Prefab
- `Assets/_Game/Scenes`：遊戲場景
- `Assets/_Game/Art`：美術素材
- `Assets/_Game/Data`：遊戲設定資料
- `Packages`：Unity 套件清單與鎖定版本
- `ProjectSettings`：Unity 專案設定

專案以生成式 AI 與 Unity MCP 協助開發；使用的提示詞、調整過程和反思會在專案簡報中說明。

## WebGL 版本

已提交 Unity WebGL 建置檔至 [`webgl-build/`](webgl-build/)，入口為 [`webgl-build/index.html`](webgl-build/index.html)。請透過 HTTP 靜態伺服器開啟，直接以 `file://` 開啟會受到瀏覽器限制。

本機預覽：在 repository 根目錄執行 `python -m http.server 8000`，再開啟 `http://localhost:8000/webgl-build/`。

若要公開遊玩，請在 GitHub repository 的 **Settings → Pages** 選擇 `main` 分支與根目錄作為發布來源；發布後的路徑為 `/webgl-build/`。