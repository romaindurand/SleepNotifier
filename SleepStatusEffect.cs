namespace SleepNotifier
{
    public sealed class SleepStatusEffect : StatusEffect
    {
        internal string Fraction = "";

        public override string GetIconText() => Fraction;
    }
}
