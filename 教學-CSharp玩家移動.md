# Godot + C# 2D 玩家移動教學

我已經幫你把專案全部建好了:場景、腳本、按鍵設定都完成。
你只需要裝好環境 → 開專案 → 按 F5。下面同時解釋每個檔案在做什麼,幫助你學習。

---

## 步驟 1:安裝環境(只需做一次)

1. **.NET 8 SDK**:<https://dotnet.microsoft.com/download/dotnet/8.0> → 下載 Windows x64 的 **SDK**(不是 Runtime)並安裝
2. **Godot 4.7 .NET 版**:<https://godotengine.org/download/windows/> → 下載 **「.NET」版本**(寫著 .NET / C# support 的那個,不是標準版)→ 解壓縮即可用

**為什麼:** C# 需要微軟的編譯器(.NET SDK),而 Godot 分成「標準版(只有 GDScript)」和「.NET 版(支援 C#)」兩種,一定要用 .NET 版。

> 驗證:開 cmd 打 `dotnet --version`,有顯示 8.x.x 就代表 SDK 裝好了。

## 步驟 2:開啟專案並執行

1. 執行 .NET 版的 `Godot_v4.7.x-stable_mono_win64.exe`
2. 專案管理員 → **Import** → 選 `D:\Gadot\Project\test\project.godot` → 開啟
3. 按 **F5**,第一次會自動編譯 C#(右下角有進度),然後遊戲視窗出現
4. 用 **WASD / 方向鍵** 移動 Godot 圖示

---

## 我幫你建好的檔案,每個在做什麼

### `main.tscn` — 主場景

節點結構:

```
Main (Node2D)                ← 場景根節點
└── Player (CharacterBody2D) ← 玩家,掛著 Player.cs
	├── Sprite2D             ← 顯示圖片(目前用 icon.svg)
	└── CollisionShape2D     ← 128x128 矩形碰撞範圍
```

- **CharacterBody2D**:專門給「程式控制移動」的角色用,內建 `MoveAndSlide()`
- **Sprite2D**:只負責顯示圖,不參與物理
- **CollisionShape2D**:物理引擎靠它判斷碰撞,沒有它角色會穿牆

### `Player.cs` — 玩家腳本(核心)

```csharp
using Godot;

public partial class Player : CharacterBody2D
{
	[Export]
	public float Speed = 300f;

	public override void _PhysicsProcess(double delta)
	{
		Vector2 direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
		Velocity = direction * Speed;
		MoveAndSlide();
	}
}
```

逐行解說:

- `public partial class Player : CharacterBody2D`:繼承節點型別,`partial` 是 Godot 的要求(它會幫你的類別產生另一半程式碼)。**類別名稱必須等於檔名**
- `[Export]`:讓 `Speed` 出現在編輯器右側 Inspector,不改程式就能調速度
- `_PhysicsProcess(double delta)`:物理更新函式,每秒固定跑 60 次,移動邏輯都寫這
- `Input.GetVector(...)`:把四個方向鍵合成一個方向向量(-1~1),斜向自動正規化,不會斜走變快
- `Velocity = direction * Speed`:速度 = 方向 × 速率(CharacterBody2D 內建屬性)
- `MoveAndSlide()`:依 Velocity 移動並自動處理碰撞滑動

### `project.godot` — 專案設定

重點設定:

- `run/main_scene="res://main.tscn"`:按 F5 時執行的場景
- `[input]` 區段:定義了 `move_left/right/up/down` 四個 action,各綁定方向鍵+WASD。程式寫「動作名稱」而非按鍵,以後改鍵位或加手把只要改這裡(編輯器內:Project → Project Settings → Input Map)

### `Test.csproj` / `Test.sln` — C# 專案檔

告訴 .NET 編譯器怎麼編譯這個專案(用 Godot.NET.Sdk)。平常不用動它們。

---

## 常見問題

- **F5 出現編譯錯誤** → 確認 `dotnet --version` 是 8 以上;確認開的是 .NET 版 Godot
- **角色不動** → 開 Project Settings → Input Map 確認四個 move_* action 存在
- **改了 Player.cs 沒生效** → 回到 Godot 視窗它會自動重新編譯;不行就按 F5 重跑

## 下一步練習建議

1. 點選 Player 節點,在 Inspector 把 Speed 改成 600 玩玩看([Export] 的威力)
2. 在 Player 底下加 **Camera2D** 子節點 → 鏡頭會跟著角色
3. 加 **StaticBody2D + CollisionShape2D** 做牆,測試碰撞
4. 進階:把 `Velocity = direction * Speed` 改成用 `MoveToward` 做加速/減速的手感

## 參考資料

- Godot C# 官方入門:<https://docs.godotengine.org/en/stable/tutorials/scripting/c_sharp/index.html>
- 2D 移動官方範例:<https://docs.godotengine.org/en/stable/tutorials/2d/2d_movement.html>
