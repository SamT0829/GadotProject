using Godot;

// UI:訂閱玩家的血量訊號,更新血條
// 用字串版 Connect,讓 2D 的 Player 和 3D 的 Player3D 都能共用這支腳本
public partial class Hud : CanvasLayer
{
	private ProgressBar _healthBar;

	public override void _Ready()
	{
		_healthBar = GetNode<ProgressBar>("HealthBar");

		// 從群組找玩家(不管是 Player 還是 Player3D,都有 HealthChanged 訊號)
		var player = GetTree().GetFirstNodeInGroup("player");
		player?.Connect("HealthChanged", Callable.From((int current, int max) => OnHealthChanged(current, max)));
	}

	private void OnHealthChanged(int current, int max)
	{
		_healthBar.MaxValue = max;
		_healthBar.Value = current;
	}
}
