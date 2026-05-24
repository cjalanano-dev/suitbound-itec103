using Godot;
using System.Collections.Generic;

// all 12 major arcana cards the player can buy
public enum Arcana
{
    None,
    // rule breakers
    TheFool,
    TheChariot,
    TheWorld,
    TheHierophant,
    // score boosters
    TheTower,
    TheHermit,
    TheEmperor,
    Justice,
    // healers
    Death,
    TheMoon,
    TheMagician,
    WheelOfFortune
}

// manages all the arcana the player has collected
public class ArtifactManager
{
    // list of arcana the player currently owns
    public List<Arcana> ActiveArcana = new List<Arcana>();

    // returns the max hand size (hierophant gives +1)
    public int GetMaxHandSize(int baseSize)
    {
        if (ActiveArcana.Contains(Arcana.TheHierophant))
        {
            return baseSize + 1;
        }
        return baseSize;
    }

    // returns max plays (chariot gives +1)
    public int GetMaxPlays(int basePlays)
    {
        if (ActiveArcana.Contains(Arcana.TheChariot))
        {
            return basePlays + 1;
        }
        return basePlays;
    }

    // returns max discards (chariot gives +1)
    public int GetMaxDiscards(int baseDiscards)
    {
        if (ActiveArcana.Contains(Arcana.TheChariot))
        {
            return baseDiscards + 1;
        }
        return baseDiscards;
    }

    // base resonance threshold, fool makes it easier
    public int GetBaseThreshold()
    {
        if (ActiveArcana.Contains(Arcana.TheFool))
        {
            return 5;
        }
        return 6;
    }

    // deep resonance threshold
    public int GetDeepThreshold()
    {
        if (ActiveArcana.Contains(Arcana.TheFool))
        {
            return 8;
        }
        return 9;
    }

    // severance threshold, world lowers it
    public int GetSeveranceThreshold()
    {
        if (ActiveArcana.Contains(Arcana.TheWorld))
        {
            return 9;
        }
        return 12;
    }

    // count how many cards of a suit are in the rift
    // magician makes number cards count as 1.5
    public int CountSuitForThreshold(List<Card> riftPile, Suit suit)
    {
        float totalCount = 0;
        bool hasMagician = ActiveArcana.Contains(Arcana.TheMagician);

        for (int i = 0; i < riftPile.Count; i++)
        {
            Card currentCard = riftPile[i];

            if (currentCard.Suit != suit)
            {
                continue; // skip cards that are a different suit
            }

            // number cards count more with the magician arcana
            if (hasMagician && currentCard.Value >= 2 && currentCard.Value <= 9)
            {
                totalCount = totalCount + 1.5f;
            }
            else
            {
                totalCount = totalCount + 1;
            }
        }

        return (int)totalCount;
    }

    // extra multiplier from tower and hermit arcana
    public int GetBonusMultiplier(int riftCount)
    {
        int bonusMult = 0;

        // tower gives +1 mult for every 3 rift cards
        if (ActiveArcana.Contains(Arcana.TheTower))
        {
            bonusMult = bonusMult + (riftCount / 3);
        }

        // hermit gives +15 mult if rift is completely empty
        if (ActiveArcana.Contains(Arcana.TheHermit) && riftCount == 0)
        {
            bonusMult = bonusMult + 15;
        }

        return bonusMult;
    }

    // emperor: face cards give extra chips equal to their chip value
    public int GetEmperorChipBonus(Card card)
    {
        if (ActiveArcana.Contains(Arcana.TheEmperor) == false)
        {
            return 0;
        }

        // face cards are jack, queen, king, ace
        if (card.Value >= 11 && card.Value <= 13)
        {
            return 10; // face card chip value
        }
        else if (card.Value == 14)
        {
            return 11; // ace chip value
        }

        return 0;
    }

    // justice: each club card scored gives +2 multiplier
    public int GetJusticeMult(List<Card> scoringCards)
    {
        if (ActiveArcana.Contains(Arcana.Justice) == false)
        {
            return 0;
        }

        int clubCount = 0;
        for (int i = 0; i < scoringCards.Count; i++)
        {
            if (scoringCards[i].Suit == Suit.Clubs)
            {
                clubCount++;
            }
        }

        return clubCount * 2;
    }

    // hierophant makes high card score nothing and cost no plays
    public bool ShouldHierophantOverride(HandType handType)
    {
        if (ActiveArcana.Contains(Arcana.TheHierophant) && handType == HandType.HighCard)
        {
            return true;
        }
        return false;
    }

    // called when a hand is scored, handles death and moon triggers
    public void OnHandScored(HandResult result, GameManager gm)
    {
        // death: scoring a straight exhumes 2 rift cards
        if (ActiveArcana.Contains(Arcana.Death) && result.Type == HandType.Straight)
        {
            gm.ExhumeCards(2);
            GD.Print("ARCANA: Death - 2 cards recovered from the Rift.");
        }

        // moon: a pure heart flush exhumes 1 rift card
        bool allHearts = true;
        for (int i = 0; i < result.ScoringCards.Count; i++)
        {
            if (result.ScoringCards[i].Suit != Suit.Hearts)
            {
                allHearts = false;
                break;
            }
        }

        bool isHeartFlush = result.Type == HandType.Flush && allHearts;
        if (ActiveArcana.Contains(Arcana.TheMoon) && isHeartFlush)
        {
            gm.ExhumeCards(1);
            GD.Print("ARCANA: The Moon - 1 card recovered from the Rift.");
        }
    }

    // called when a skirmish ends, handles wheel of fortune payout
    public void OnSkirmishEnded(GameManager gm, List<Card> riftPile)
    {
        if (ActiveArcana.Contains(Arcana.WheelOfFortune) && gm.ArcanaTokens > 0)
        {
            int bonusCoins = gm.ArcanaTokens * 4;
            gm.AddCoins(bonusCoins);
            GD.Print("ARCANA: Wheel of Fortune - tokens paid out $" + bonusCoins);
        }
    }

    // stub so old code doesnt break
    public bool TryDeathDefiance(GameManager gm)
    {
        return false;
    }

    // maps arcana enums to their image file names
    public static string GetImagePath(Arcana arcana)
    {
        string fileName = "";

        if (arcana == Arcana.TheFool)
        {
            fileName = "Fool";
        }
        else if (arcana == Arcana.TheChariot)
        {
            fileName = "Chariot";
        }
        else if (arcana == Arcana.TheWorld)
        {
            fileName = "World";
        }
        else if (arcana == Arcana.TheHierophant)
        {
            fileName = "Hierophant";
        }
        else if (arcana == Arcana.TheTower)
        {
            fileName = "Tower";
        }
        else if (arcana == Arcana.TheHermit)
        {
            fileName = "Hermit";
        }
        else if (arcana == Arcana.TheEmperor)
        {
            fileName = "Emperor";
        }
        else if (arcana == Arcana.Justice)
        {
            fileName = "Justice";
        }
        else if (arcana == Arcana.Death)
        {
            fileName = "Death";
        }
        else if (arcana == Arcana.TheMoon)
        {
            fileName = "Moon";
        }
        else if (arcana == Arcana.TheMagician)
        {
            fileName = "Magician";
        }
        else if (arcana == Arcana.WheelOfFortune)
        {
            fileName = "Wheel of Fortune";
        }
        else
        {
            return null; // unknown arcana, no image
        }

        return "res://Assets/Arcana/" + fileName + ".png";
    }

    // returns a short description of what each arcana does
    // shown in the hover tooltip on the main board
    public static string GetDescription(Arcana arcana)
    {
        if (arcana == Arcana.TheFool)
        {
            return "THE FOOL\nResonance thresholds lower by 1.\nBase: 6→5   Deep: 9→8";
        }
        else if (arcana == Arcana.TheChariot)
        {
            return "THE CHARIOT\n+1 Max Plays and +1 Max Discards\nevery skirmish, permanently.";
        }
        else if (arcana == Arcana.TheWorld)
        {
            return "THE WORLD\nSeverance primer drops from\n12 Rift cards to 9.";
        }
        else if (arcana == Arcana.TheHierophant)
        {
            return "THE HIEROPHANT\nHand size 8→9.\nHigh Card scores 0 and costs 0 Plays.";
        }
        else if (arcana == Arcana.TheTower)
        {
            return "THE TOWER\n+1 Multiplier per every\n3 cards in the Rift.";
        }
        else if (arcana == Arcana.TheHermit)
        {
            return "THE HERMIT\n+15 Multiplier while\nthe Rift is completely empty.";
        }
        else if (arcana == Arcana.TheEmperor)
        {
            return "THE EMPEROR\nFace cards (J/Q/K/A) contribute\ndouble chip value when scored.";
        }
        else if (arcana == Arcana.Justice)
        {
            return "JUSTICE\nEach Club card scored\ngrants +2 Multiplier.";
        }
        else if (arcana == Arcana.Death)
        {
            return "DEATH\nScoring a Straight exhumes\n2 oldest Rift cards to the deck.";
        }
        else if (arcana == Arcana.TheMoon)
        {
            return "THE MOON\nA pure Heart Flush exhumes\n1 Rift card back to the deck.";
        }
        else if (arcana == Arcana.TheMagician)
        {
            return "THE MAGICIAN\nNumber cards (2-9) in the Rift\ncount as 1.5× toward thresholds.";
        }
        else if (arcana == Arcana.WheelOfFortune)
        {
            return "WHEEL OF FORTUNE\nEach Arcana Token earned via\nDiamond Resonance pays +$4 at skirmish end.";
        }
        else
        {
            return "Unknown Arcana";
        }
    }
}
