using Godot;

// 3D 版敵人:對照 Enemy.cs 看差異。追擊玩家 → 進入範圍後停下畫紅色警示圈(預告)→ 過幾秒才真的造成傷害
public partial class Enemy3D : CharacterBody3D
{
	private enum State { Chasing, Telegraphing, Cooldown }
	private enum AttackKind { Circle, Rectangle } // atk1 = 原本的圓圈範圍攻擊,atk2 = 新增的長方形直線攻擊

	[Export] public float Speed = 3f;             // 追擊速度(公尺/秒)
	[Export] public int Health = 30;
	[Export] public float AttackRange = 3f;       // 玩家進入這個距離,敵人停下開始預告
	[Export] public float AttackRadius = 1.2f;    // atk1 攻擊實際命中半徑,也是紅圈大小
	[Export] public int AttackDamage = 15;        // 攻擊命中造成的傷害
	[Export] public float TelegraphDuration = 0.8f; // 預告持續幾秒(越久玩家越好閃)
	[Export] public float AttackCooldown = 1.2f;    // 攻擊完後的冷卻時間,才會再次行動

	[Export] public float RectAttackWidth = 1.6f;   // atk2 長方形攻擊範圍的寬度
	[Export] public float RectAttackLength = 3.5f;  // atk2 長方形攻擊範圍的長度(從敵人正前方延伸出去)
	[Export] public float CubeEffectDuration = 0.25f; // atk2 命中特效 cube 存在的時間,之後會被 destroy

	private static readonly Color CircleWarningColor = new Color(1f, 0.1f, 0.1f);
	private static readonly Color RectWarningColor = new Color(1f, 0.55f, 0f);

	private Player3D _player;
	private MeshInstance3D _warningMesh;
	private StandardMaterial3D _warningMaterial;
	private MeshInstance3D _warningMeshRect;
	private StandardMaterial3D _warningMaterialRect;
	private State _state = State.Chasing;
	private AttackKind _currentAttack = AttackKind.Circle;
	private Vector3 _attackDirection = Vector3.Forward;
	private float _stateTimer;
	private float _flashTimer;

	public override void _Ready()
	{
		_player = GetTree().GetFirstNodeInGroup("player") as Player3D;
		_warningMesh = GetNode<MeshInstance3D>("AttackWarning");

		// 複製一份材質給自己專用,避免多個敵人共用同一份材質資源、互相干擾透明度動畫
		_warningMaterial = (StandardMaterial3D)_warningMesh.GetSurfaceOverrideMaterial(0).Duplicate();
		_warningMesh.SetSurfaceOverrideMaterial(0, _warningMaterial);
		_warningMesh.Visible = false;

		// 警示圈大小跟著 AttackRadius 走,兩者永遠一致(圓盤模型半徑本來是 1,用 Scale 縮放成實際大小)
		_warningMesh.Scale = new Vector3(AttackRadius, 1f, AttackRadius);

		// atk2:長方形預告,同樣複製一份專用材質,大小則直接改 BoxMesh 的 Size(而不是用 Scale,方便長寬各自控制)
		_warningMeshRect = GetNode<MeshInstance3D>("AttackWarningRect");
		_warningMaterialRect = (StandardMaterial3D)_warningMeshRect.GetSurfaceOverrideMaterial(0).Duplicate();
		_warningMeshRect.SetSurfaceOverrideMaterial(0, _warningMaterialRect);

		var rectMesh = (BoxMesh)_warningMeshRect.Mesh.Duplicate();
		rectMesh.Size = new Vector3(RectAttackWidth, 0.05f, RectAttackLength);
		_warningMeshRect.Mesh = rectMesh;
		_warningMeshRect.Visible = false;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_player == null || !IsInstanceValid(_player)) return;
		float dt = (float)delta;

		switch (_state)
		{
			case State.Chasing:
				ChaseAndCheckRange();
				break;

			case State.Telegraphing:
				// 預告期間站定不動,方便玩家判斷要往哪裡躲
				Velocity = Vector3.Zero;
				MoveAndSlide();
				UpdateTelegraph(dt);
				break;

			case State.Cooldown:
				Velocity = Vector3.Zero;
				MoveAndSlide();
				_stateTimer -= dt;
				if (_stateTimer <= 0f)
					_state = State.Chasing;
				break;
		}

		if (_flashTimer > 0)
		{
			_flashTimer -= dt;
			if (_flashTimer <= 0)
				Scale = Vector3.One;
		}
	}

	private void ChaseAndCheckRange()
	{
		Vector3 toPlayer = _player.GlobalPosition - GlobalPosition;
		toPlayer.Y = 0;
		float distance = toPlayer.Length();

		if (distance <= AttackRange)
		{
			// 進入攻擊距離:停下來,隨機選一種攻擊並開始畫警示範圍
			_state = State.Telegraphing;
			_stateTimer = TelegraphDuration;
			_attackDirection = distance > 0.0001f ? toPlayer.Normalized() : Vector3.Forward;
			_currentAttack = (GD.Randi() % 2 == 0) ? AttackKind.Circle : AttackKind.Rectangle;

			if (_currentAttack == AttackKind.Circle)
			{
				_warningMesh.Visible = true;
				_warningMeshRect.Visible = false;
			}
			else
			{
				PositionRectWarning();
				_warningMeshRect.Visible = true;
				_warningMesh.Visible = false;
			}
			return;
		}

		Velocity = toPlayer.Normalized() * Speed;
		MoveAndSlide();
	}

	// atk2:把長方形警示框擺到「正前方朝玩家」的方向上,長邊對齊 _attackDirection
	private void PositionRectWarning()
	{
		Vector3 forward = _attackDirection;
		float angle = Mathf.Atan2(forward.X, forward.Z);
		_warningMeshRect.RotationDegrees = new Vector3(0f, Mathf.RadToDeg(angle), 0f);
		_warningMeshRect.Position = new Vector3(0f, -0.98f, 0f) + forward * (RectAttackLength / 2f);
	}

	private void UpdateTelegraph(float dt)
	{
		_stateTimer -= dt;

		// progress: 0 → 1,越接近攻擊時間警示框閃得越快,提醒玩家「快打下去了」
		float progress = 1f - Mathf.Clamp(_stateTimer / TelegraphDuration, 0f, 1f);
		float flashSpeed = Mathf.Lerp(3f, 14f, progress);
		float alpha = Mathf.Lerp(0.25f, 0.7f, (Mathf.Sin(_stateTimer * flashSpeed) + 1f) / 2f);

		Color baseColor = _currentAttack == AttackKind.Circle ? CircleWarningColor : RectWarningColor;
		StandardMaterial3D activeMaterial = _currentAttack == AttackKind.Circle ? _warningMaterial : _warningMaterialRect;
		activeMaterial.AlbedoColor = new Color(baseColor.R, baseColor.G, baseColor.B, alpha);

		if (_stateTimer <= 0f)
			ResolveAttack();
	}

	private void ResolveAttack()
	{
		_warningMesh.Visible = false;
		_warningMeshRect.Visible = false;

		if (_currentAttack == AttackKind.Circle)
		{
			// 判定「攻擊落下當下」玩家還在不在範圍內,躲開就不會扣血
			float distance = (_player.GlobalPosition - GlobalPosition).Length();
			if (distance <= AttackRadius)
				_player.TakeDamage(AttackDamage);
		}
		else
		{
			ResolveRectAttack();
		}

		_state = State.Cooldown;
		_stateTimer = AttackCooldown;
	}

	// atk2:delay(預告)結束後,生成 cube 特效並判定玩家是否還站在長方形範圍內
	private void ResolveRectAttack()
	{
		Vector3 forward = _attackDirection;
		Vector3 sideAxis = new Vector3(-forward.Z, 0f, forward.X);

		Vector3 toPlayer = _player.GlobalPosition - GlobalPosition;
		toPlayer.Y = 0f;
		float forwardDist = toPlayer.Dot(forward);
		float sideDist = Mathf.Abs(toPlayer.Dot(sideAxis));
		bool hit = forwardDist >= 0f && forwardDist <= RectAttackLength && sideDist <= RectAttackWidth / 2f;

		SpawnAttackCube(forward);

		if (hit)
			_player.TakeDamage(AttackDamage);
	}

	// 生成攻擊特效 cube,打到玩家後短暫停留再自我 destroy
	private void SpawnAttackCube(Vector3 forward)
	{
		float cubeHeight = 1.2f;
		var cube = new MeshInstance3D
		{
			Mesh = new BoxMesh { Size = new Vector3(RectAttackWidth, cubeHeight, RectAttackLength) }
		};

		var cubeMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(1f, 0.3f, 0f, 0.85f),
			EmissionEnabled = true,
			Emission = new Color(1f, 0.3f, 0f)
		};
		cube.MaterialOverride = cubeMaterial;

		Vector3 center = GlobalPosition + forward * (RectAttackLength / 2f);
		center.Y = GlobalPosition.Y - 0.98f + cubeHeight / 2f;

		float angle = Mathf.Atan2(forward.X, forward.Z);
		var basis = new Basis(Vector3.Up, angle);
		cube.GlobalTransform = new Transform3D(basis, center);

		GetParent().AddChild(cube);

		// 攻擊結束後 destroy 掉 cube
		GetTree().CreateTimer(CubeEffectDuration).Timeout += () =>
		{
			if (IsInstanceValid(cube))
				cube.QueueFree();
		};
	}

	public void TakeDamage(int amount)
	{
		Health -= amount;
		Scale = new Vector3(1.3f, 1.3f, 1.3f); // 3D 沒有 Modulate,改用瞬間放大當受擊回饋
		_flashTimer = 0.1f;

		if (Health <= 0)
			QueueFree();
	}
}
