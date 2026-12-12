public class AttackState : EnemyState
{
    private bool attacked;

    public AttackState(Enemy enemy) : base(enemy) { }

    public override void Enter()
    {
        base.Enter();
        attacked = false;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        EnemyData d = enemy.Data;

        if (!enemy.HasLiveTarget)
        {
            enemy.StateMachine.ChangeState(enemy.Idle);
            return;
        }

        if (!attacked && timeInState >= d.attackWindup)
        {
            enemy.PerformAttack();
            Enemy.NotifyAttacked(enemy);
            attacked = true;
        }

        if (attacked && timeInState >= d.attackWindup + d.attackCooldown)
        {
            if (enemy.DistanceToTarget <= d.attackRange) enemy.StateMachine.ChangeState(this, reenter: true);
            else enemy.StateMachine.ChangeState(enemy.Chase);
        }
    }

    public override void FixedTick(float dt)
    {
        enemy.Navigator.Brake(enemy.Data.acceleration);
        if (enemy.HasLiveTarget) enemy.FaceTowards(enemy.Target.position - enemy.Body.position, dt);
    }
}
