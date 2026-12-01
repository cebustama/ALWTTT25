namespace ALWTTT.Enums
{
    public enum SpecialKeywords
    {
        Stress, // Musician HP
        Vibe, // Audience Member HP
        Convinced, // "defeated"
        Tall, // Blocks characters behind
        Consume,
        Exhaust,
        Ethereal,
        // [ETEREA-2 / D1=A] The keyword IS the rule: the card cannot be played from the hand
        // (GigManager.EvaluateCardPlayability). ALWAYS append: assets store the index.
        Unplayable
    }
}