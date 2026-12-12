public class StaggeredState : EnemyState
{
    private const float BrakeFactor = 0.25f;

    public StaggeredState(Enemy enemy) : base(enemy) { }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (timeInState >= enemy.Data.staggerDuration)
            enemy.StateMachine.ChangeState(enemy.HasLiveTarget ? enemy.Chase : enemy.Idle);
    }

    public override void FixedTick(float dt) => enemy.Navigator.Brake(enemy.Data.acceleration * BrakeFactor);
}
