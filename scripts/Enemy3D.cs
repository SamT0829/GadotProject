using Godot;

// 3D 版敵人:對照 Enemy.cs 看差異。追擊玩家 → 進入範圍後停下畫紅色警示圈(預告)→ 過幾秒才真的造成傷害
public partial class Enemy3D : CharacterBody3D
{
    private enum State { Chasing, Telegraphing, Cooldown }

    [Export] public float Speed = 3f;             // 追擊速度(公尺/秒)
    [Export] public int Health = 30;
    [Export] public float AttackRange = 3f;       // 玩家進入這個距離,敵人停下開始預告
    [Export] public float AttackRadius = 1.2f;    // 攻擊實際命中半徑,也是紅圈大小
    [Export] public int AttackDamage = 15;        // 攻擊命中造成的傷害
    [Export] public float TelegraphDuration = 0.8f; // 預告持續幾秒(越久玩家越好閃)
    [Export] public float AttackCooldown = 1.2f;    // 攻擊完後的冷卻時間,才會再次行動

    private Player3D _player;
    private MeshInstance3D _warningMesh;
    private StandardMaterial3D _warningMaterial;
    private State _state = State.Chasing;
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
            // 進入攻擊距離:停下來,開始畫紅色警示圈
            _state = State.Telegraphing;
            _stateTimer = TelegraphDuration;
            _warningMesh.Visible = true;
            return;
        }

        Velocity = toPlayer.Normalized() * Speed;
        MoveAndSlide();
    }

    private void UpdateTelegraph(float dt)
    {
        _stateTimer -= dt;

        // progress: 0 → 1,越接近攻擊時間紅圈閃得越快,提醒玩家「快打下去了」
        float progress = 1f - Mathf.Clamp(_stateTimer / TelegraphDuration, 0f, 1f);
        float flashSpeed = Mathf.Lerp(3f, 14f, progress);
        float alpha = Mathf.Lerp(0.25f, 0.7f, (Mathf.Sin(_stateTimer * flashSpeed) + 1f) / 2f);
        _warningMaterial.AlbedoColor = new Color(1f, 0.1f, 0.1f, alpha);

        if (_stateTimer <= 0f)
            ResolveAttack();
    }

    private void ResolveAttack()
    {
        _warningMesh.Visible = false;

        // 判定「攻擊落下當下」玩家還在不在範圍內,躲開就不會扣血
        float distance = (_player.GlobalPosition - GlobalPosition).Length();
        if (distance <= AttackRadius)
            _player.TakeDamage(AttackDamage);

        _state = State.Cooldown;
        _stateTimer = AttackCooldown;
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
