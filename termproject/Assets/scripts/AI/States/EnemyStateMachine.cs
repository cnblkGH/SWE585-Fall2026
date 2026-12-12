using System;

public class EnemyStateMachine
{
    public EnemyState Current { get; private set; }

    public event Action<EnemyState, EnemyState> StateChanged;

    public void ChangeState(EnemyState next, bool reenter = false)
    {
        if (next == Current && !reenter) return;

        EnemyState previous = Current;
        Current?.Exit();
        Current = next;
        Current?.Enter();
        StateChanged?.Invoke(previous, next);
    }

    public void Tick(float dt) => Current?.Tick(dt);
    public void FixedTick(float dt) => Current?.FixedTick(dt);
}
