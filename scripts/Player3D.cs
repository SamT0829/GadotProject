using Godot;
using System.Collections.Generic;

// 3D 版玩家:邏輯和 2D 版幾乎一樣,對照著看差異
// 主要差異:CharacterBody2D→3D、Vector2→Vector3、地面是 XZ 平面(Y 是高度)
public partial class Player3D : CharacterBody3D
{
	[Signal]
	public delegate void HealthChangedEventHandler(int current, int max);

	[Export] public float Speed = 6f;            // 3D 單位是「公尺」,不是像素!
	[Export] public int MaxHealth = 100;
	[Export] public int SwordDamage = 10;
	[Export] public float SwingDuration = 0.25f;
	[Export] public float SwingArcDegrees = 150f;

	private int _health;
	private Node3D _swordPivot;
	private Area3D _hitbox;
	private MeshInstance3D _mesh;
	private Vector3 _facing = Vector3.Forward; // Godot 3D 的「前方」是 -Z
	private bool _swinging;
	private float _swingTime;
	private float _invincibleTimer;
	private readonly HashSet<Enemy3D> _hitThisSwing = new();

	public override void _Ready()
	{
		_health = MaxHealth;
		_swordPivot = GetNode<Node3D>("SwordPivot");
		_hitbox = GetNode<Area3D>("SwordPivot/Hitbox");
		_mesh = GetNode<MeshInstance3D>("MeshInstance3D");
		CallDeferred(MethodName.EmitHealth);
	}

	public void EmitHealth()
	{
		EmitSignal(SignalName.HealthChanged, _health, MaxHealth);
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		// ---- 移動:2D 輸入 (x, y) 對應到 3D 地面 (x, z)----
		// 螢幕上下 = 3D 世界的 Z 軸,Y 軸變成高度(這裡不跳躍所以 Y 恆為 0)
		Vector2 input = Input.GetVector("move_left", "move_right", "move_up", "move_down");
		Vector3 direction = new Vector3(input.X, 0, input.Y);
		Velocity = direction * Speed;
		MoveAndSlide();

		if (direction != Vector3.Zero)
			_facing = direction.Normalized();

		// ---- 揮劍(繞 Y 軸/垂直軸旋轉,像直升機槳)----
		if (Input.IsActionJustPressed("attack") && !_swinging)
			StartSwing();

		if (_swinging)
			UpdateSwing(dt);
		else
			_swordPivot.Rotation = new Vector3(0, FacingYaw(), 0);

		// ---- 無敵閃爍:3D 沒有 Modulate,改用顯示/隱藏 Mesh ----
		if (_invincibleTimer > 0)
		{
			_invincibleTimer -= dt;
			_mesh.Visible = _invincibleTimer <= 0 || ((int)(_invincibleTimer * 10)) % 2 == 0;
		}
	}

	// 把面向向量換算成繞 Y 軸的角度(3D 的「朝向」是旋轉角 Yaw)
	private float FacingYaw()
	{
		return Mathf.Atan2(-_facing.X, -_facing.Z);
	}

	private void StartSwing()
	{
		_swinging = true;
		_swingTime = 0f;
		_hitThisSwing.Clear();
		_hitbox.Monitoring = true;
	}

	private void UpdateSwing(float dt)
	{
		_swingTime += dt;
		float progress = Mathf.Min(_swingTime / SwingDuration, 1f);

		float half = Mathf.DegToRad(SwingArcDegrees) / 2f;
		float yaw = FacingYaw() + Mathf.Lerp(half, -half, progress);
		_swordPivot.Rotation = new Vector3(0, yaw, 0);

		foreach (Node3D body in _hitbox.GetOverlappingBodies())
		{
			if (body is Enemy3D enemy && _hitThisSwing.Add(enemy))
				enemy.TakeDamage(SwordDamage);
		}

		if (progress >= 1f)
		{
			_swinging = false;
			_hitbox.Monitoring = false;
		}
	}

	public void TakeDamage(int amount)
	{
		if (_invincibleTimer > 0) return;

		_health = Mathf.Max(_health - amount, 0);
		_invincibleTimer = 1f;
		EmitSignal(SignalName.HealthChanged, _health, MaxHealth);

		if (_health <= 0)
			GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
	}
}
