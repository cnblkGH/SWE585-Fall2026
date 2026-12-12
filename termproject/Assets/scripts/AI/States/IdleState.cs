public class IdleState : EnemyState
{
    public IdleState(Enemy enemy) : base(enemy) { }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (enemy.HasLiveTarget) enemy.StateMachine.ChangeState(enemy.Chase);
    }

    public override void FixedTick(float dt) => enemy.Navigator.Brake(enemy.Data.acceleration);
}
