namespace Game.Combat
{
    /// <summary>
    /// Payload of <see cref="Health.Damaged"/>: the damage as given, the HP actually removed after
    /// clamping (less than <c>Info.Amount</c> on overkill) and the HP left after the hit.
    /// </summary>
    public readonly struct DamageResult
    {
        public readonly DamageInfo Info;
        public readonly int HpRemoved;
        public readonly int CurrentHp;

        public DamageResult(DamageInfo info, int hpRemoved, int currentHp)
        {
            Info = info;
            HpRemoved = hpRemoved;
            CurrentHp = currentHp;
        }
    }
}
