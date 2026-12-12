// Reference: State pattern, https://gameprogrammingpatterns.com/state.html
public abstract class EnemyState
{
    protected readonly Enemy enemy;
    protected float timeInState;

    protected EnemyState(Enemy enemy) => this.enemy = enemy;

    public virtual void Enter() => timeInState = 0f;
    public virtual void Exit() { }

    public virtual void Tick(float dt) => timeInState += dt;

    public virtual void FixedTick(float dt) { }
}
