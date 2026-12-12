public class Rusher : Enemy
{
    public override void PerformAttack()
    {
        if (!HasLiveTarget) return;
        if (DistanceToTarget > Data.attackRange + Data.attackReachBonus) return;
        DamageTarget(Data.attackDamage);
    }
}
