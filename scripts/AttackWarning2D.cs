using Godot;

// 攻擊預告圈(2D):用 _Draw() 畫一個紅色半透明圓,提示玩家攻擊範圍
// 只負責「畫」,不含任何邏輯判斷,由 Enemy.cs 控制什麼時候顯示、多透明
public partial class AttackWarning2D : Node2D
{
    public float Radius = 100f;
    public float Alpha = 0f; // 0 = 完全隱形,1 = 全紅,由 Enemy.cs 每幀更新

    public override void _Draw()
    {
        if (Alpha <= 0f) return;

        // 填滿的圓(半透明紅色範圍)
        DrawCircle(Vector2.Zero, Radius, new Color(1f, 0.15f, 0.15f, Alpha * 0.45f));
        // 外圍描邊,讓範圍邊界更清楚
        DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 48, new Color(1f, 0.2f, 0.2f, Alpha), 3f);
    }

    // Godot 不會自動偵測 Alpha/Radius 改變,改完數值後要呼叫這個才會重畫
    public void Refresh()
    {
        QueueRedraw();
    }
}
