using Godot;

// boss types for the boss skirmish rounds
public enum BossType { None, Siphon, Cascade, Taxidermist, Aristocrat, Purist, Hoarder, Anchor, Reflection }

// this static class just gives back descriptions for each boss
public static class BossManager
{
    // returns a string that describes what the boss does
    public static string GetDescription(BossType bossType)
    {
        if (bossType == BossType.Siphon)
        {
            return "Play: 2 oldest Rift cards return to deck.";
        }
        else if (bossType == BossType.Cascade)
        {
            return "Discard: 2 random deck cards go to Rift.";
        }
        else if (bossType == BossType.Taxidermist)
        {
            return "Play: Deck bleeds to Rift for missing cards under 5.";
        }
        else if (bossType == BossType.Aristocrat)
        {
            return "Discard: Number cards (2-9) return to deck instead of Rift.";
        }
        else if (bossType == BossType.Purist)
        {
            return "Play: Non-scoring cards go to Rift instead of deck.";
        }
        else if (bossType == BossType.Hoarder)
        {
            return "Discard: Max 3 cards allowed.";
        }
        else if (bossType == BossType.Anchor)
        {
            return "Play: Highest unplayed card goes to Rift.";
        }
        else if (bossType == BossType.Reflection)
        {
            return "INVERTED: Played cards go to Rift. Discarded cards go to deck.";
        }
        else
        {
            return "Standard Rules";
        }
    }
}
