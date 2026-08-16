public readonly struct DamageContext
{
    public DamageContext(float rawDamage)
    {
        RawDamage = rawDamage;
    }

    public float RawDamage { get; }
}
