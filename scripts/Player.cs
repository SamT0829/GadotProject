using Godot;
using System.Collections.Generic;

// 玩家:移動 + 揮劍攻擊 + 血量
public partial class Player : CharacterBody2D
{
	// [Signal] 宣告一個訊號:血量改變時通知別人(UI 會訂閱它)
	// C# 的訊號名稱必須以 EventHandler 結尾
	[Signal]
	public delegate void HealthChangedEventHandler(int current, int max);

	[Export] public float Speed = 300f;          // 移動速度(像素/秒)
	[Export] public int MaxHealth = 100;         // 最大血量
	[Export] public int SwordDamage = 10;        // 劍的傷害
	[Export] public float SwingDuration = 0.25f; // 揮一次劍的秒數
	[Export] public float SwingArcDegrees = 150f;// 揮劍的扇形角度

	private int _health;
	private Node2D _swordPivot;   // 劍的旋轉軸(旋轉它 = 揮劍)
	private Area2D _hitbox;       // 劍的攻擊判定區
	private Vector2 _facing = Vector2.Right; // 目前面向(決定劍指哪)
	private bool _swinging;
	private float _swingTime;
	private float _invincibleTimer; // 受傷後的無敵時間,防止連續扣血
	private readonly HashSet<Enemy> _hitThisSwing = new(); // 一次揮擊中已打中的敵人(避免同一刀重複傷害)

	public override void _Ready()
	{
		_health = MaxHealth;
		_swordPivot = GetNode<Node2D>("SwordPivot");
		_hitbox = GetNode<Area2D>("SwordPivot/Hitbox");
		// 用 CallDeferred 延後發送初始血量,確保 UI 已經準備好在聽
		CallDeferred(MethodName.EmitHealth);
	}

	public void EmitHealth()
	{
		EmitSignal(SignalName.HealthChanged, _health, MaxHealth);
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		// ---- 移動 ----
		Vector2 direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
		Velocity = direction * Speed;
		MoveAndSlide();

		// 有輸入時記住面向,劍才知道要指哪個方向
		if (direction != Vector2.Zero)
			_facing = direction.Normalized();

		// ---- 揮劍 ----
		if (Input.IsActionJustPressed("attack") && !_swinging)
			StartSwing();

		if (_swinging)
			UpdateSwing(dt);
		else
			_swordPivot.Rotation = _facing.Angle(); // 平常劍跟著面向

		// ---- 無敵時間(受傷後 1 秒),閃爍表示 ----
		if (_invincibleTimer > 0)
		{
			_invincibleTimer -= dt;
			bool blink = ((int)(_invincibleTimer * 10)) % 2 == 0;
			Modulate = _invincibleTimer > 0 && blink ? new Color(1, 1, 1, 0.4f) : Colors.White;
		}
	}

	private void StartSwing()
	{
		_swinging = true;
		_swingTime = 0f;
		_hitThisSwing.Clear();
		_hitbox.Monitoring = true; // 只在揮劍期間開啟攻擊判定
	}

	private void UpdateSwing(float dt)
	{
		_swingTime += dt;
		float progress = Mathf.Min(_swingTime / SwingDuration, 1f);

		// 從面向的 -75° 掃到 +75°(共 150°),做出「揮」的動作
		float half = Mathf.DegToRad(SwingArcDegrees) / 2f;
		_swordPivot.Rotation = _facing.Angle() + Mathf.Lerp(-half, half, progress);

		// 檢查劍碰到誰;HashSet.Add 回傳 false 代表這刀已打過他
		foreach (Node2D body in _hitbox.GetOverlappingBodies())
		{
			if (body is Enemy enemy && _hitThisSwing.Add(enemy))
				enemy.TakeDamage(SwordDamage);
		}

		if (progress >= 1f)
		{
			_swinging = false;
			_hitbox.Monitoring = false;
		}
	}

	// 敵人碰到玩家時會呼叫這個
	public void TakeDamage(int amount)
	{
		if (_invincibleTimer > 0) return; // 無敵中,不扣血

		_health = Mathf.Max(_health - amount, 0);
		_invincibleTimer = 1f;
		EmitSignal(SignalName.HealthChanged, _health, MaxHealth);

		if (_health <= 0)
		{
			// 死亡:重新載入場景(用 CallDeferred 避免在物理回呼中直接重載)
			GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
		}
	}
}
