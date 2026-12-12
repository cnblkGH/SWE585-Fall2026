using UnityEngine;

public class DeadState : EnemyState
{
    public DeadState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        base.Enter();
        if (enemy.ToppleOnDeath) enemy.Body.constraints = RigidbodyConstraints.None;
    }

    public override void Exit() => enemy.Body.constraints = Enemy.AliveConstraints;

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (timeInState >= enemy.Data.corpseTime) enemy.Despawn();
    }
}
