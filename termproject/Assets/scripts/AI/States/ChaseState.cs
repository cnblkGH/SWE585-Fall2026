public class ChaseState : EnemyState
{
    public ChaseState(Enemy enemy) : base(enemy) { }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (!enemy.HasLiveTarget) enemy.StateMachine.ChangeState(enemy.Idle);
        else if (enemy.DistanceToTarget <= enemy.Data.attackRange) enemy.StateMachine.ChangeState(enemy.Attack);
    }

    public override void FixedTick(float dt)
    {
        if (!enemy.HasLiveTarget) return;
        enemy.Navigator.MoveTowards(enemy.Target.position, enemy.Data.moveSpeed, enemy.Data.acceleration, dt);
        enemy.FaceTowards(enemy.Navigator.DesiredDirection, dt);
    }
}
