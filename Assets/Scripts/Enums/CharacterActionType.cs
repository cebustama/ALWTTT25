namespace ALWTTT.Enums
{
    // TODO: Rename to CharacterActionType
    public enum CharacterActionType
    {
        // Tagets Audience
        AddVibe = 0,
        BlockVibe = 1,
        RemoveVibe = 2,
        // Targets Band
        AddStress = 3,
        BlockStress = 4,
        HealStress = 5,
        // Targets song
        AddHooked = 6,
        AddHeckled = 7,
        AddStun = 8,
        AddDazzled = 9,
        // Other (movement, etc)
        MoveToFront = 10,

        // [B3-content-audience pass2] SO-based status application from audience abilities.
        // Audience-side counterpart to the card pipeline's ApplyStatusEffectSpec.
        // Reads StatusEffectSO from CharacterActionData.StatusEffect; uses ActionValue as stacksDelta.
        ApplyStatusEffect = 11,

        // [ETEREA-2 / D3] The audience slips a card into the player's hand or piles for this gig
        // (StS Dazed / Wound). Reads CharacterActionData.CardToAdd + CardDestination; ActionValue
        // is the number of copies (rounded, min 1). Target the action at Self.
        AddCardToDeck = 12,

        GainInspiration = 100,
        LoseInspiration = 101
    }
}