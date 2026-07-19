using Godot;

// 2D 版敵人:追擊玩家 → 進入範圍後停下畫紅色警示圈(預告)→ 過幾秒才真的造成傷害
public partial class Enemy : CharacterBody2D
{
    // 敵人的三種狀態,任何時刻只會是其中一種
    private enum State { Chasing, Telegraphing, Cooldown }

    [Export] public float Speed = 120f;           // 追擊速度(像素/秒)
    [Export] public int Health = 30;
    [Export] public float AttackRange = 220f;     // 玩家進入這個距離,敵人停下開始預告
    [Export] public float AttackRadius = 100f;    // 攻擊實際命中半徑,也是紅圈大小
    [Export] public int AttackDamage = 15;        // 攻擊命中造成的傷害
    [Export] public float TelegraphDuration = 0.8f; // 預告持續幾秒(越久玩家越好閃)
    [Export] public float AttackCooldown = 1.2f;    // 攻擊完後的冷卻時間,才會再次行動

    private Player _player;
    private AttackWarning2D _warning;
    private State _state = State.Chasing;
    private float _stateTimer;
    private float _flashTimer; // 受傷白閃計時

    public override void _Ready()
    {
        _player = GetTree().GetFirstNodeInGroup("player") as Player;
        _warning = GetNode<AttackWarning2D>("AttackWarning");
        _warning.Radius = AttackRadius;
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
                Velocity = Vector2.Zero;
                MoveAndSlide();
                UpdateTelegraph(dt);
                break;

            case State.Cooldown:
                Velocity = Vector2.Zero;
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
                Modulate = Colors.White;
        }
    }

    private void ChaseAndCheckRange()
    {
        Vector2 toPlayer = _player.GlobalPosition - GlobalPosition;
        float distance = toPlayer.Length();

        if (distance <= AttackRange)
        {
            // 進入攻擊距離:停下來,開始畫紅色警示圈
            _state = State.Telegraphing;
            _stateTimer = TelegraphDuration;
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
        _warning.Alpha = Mathf.Lerp(0.35f, 1f, (Mathf.Sin(_stateTimer * flashSpeed) + 1f) / 2f);
        _warning.Refresh();

        if (_stateTimer <= 0f)
            ResolveAttack();
    }

    private void ResolveAttack()
    {
        _warning.Alpha = 0f;
        _warning.Refresh();

        // 判定「攻擊落下當下」玩家還在不在範圍內,躲開就不會扣血
        float distance = (_player.GlobalPosition - GlobalPosition).Length();
        if (distance <= AttackRadius)
            _player.TakeDamage(AttackDamage);

        _state = State.Cooldown;
        _stateTimer = AttackCooldown;
    }

    // 被玩家的劍打中時呼叫
    public void TakeDamage(int amount)
    {
        Health -= amount;
        Modulate = new Color(10, 10, 10); // 過曝白閃,表示被打中
        _flashTimer = 0.1f;

        if (Health <= 0)
            QueueFree();
    }
}
