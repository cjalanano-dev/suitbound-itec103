using System.Collections.Generic;
using Godot;

// all the different types of poker hands
public enum HandType
{
    HighCard,
    Pair,
    TwoPair,
    ThreeOfAKind,
    Straight,
    Flush,
    FullHouse,
    FourOfAKind,
    StraightFlush,
    RoyalFlush
}

// this holds the result of evaluating a hand
public class HandResult
{
    public HandType Type;
    public int BaseChips;
    public int BaseMult;
    public List<Card> ScoringCards = new List<Card>();
}

// this class checks what kind of hand the player has
public static class HandEvaluator
{
    // base chip and multiplier values for each hand type
    // i got these values from balatro basically
    private static int[] chipValues  = { 5, 10, 20, 30, 30, 35, 40, 60, 100, 250 };
    private static int[] multValues  = { 1,  2,  2,  3,  4,  4,  4,  7,   8,  10 };

    public static HandResult Evaluate(List<Card> cardList)
    {
        // make sure we actually have cards
        if (cardList == null || cardList.Count == 0)
        {
            HandResult emptyResult = new HandResult();
            emptyResult.Type = HandType.HighCard;
            emptyResult.BaseChips = 0;
            emptyResult.BaseMult = 0;
            return emptyResult;
        }

        // sort cards from highest to lowest value
        List<Card> sorted = new List<Card>(cardList);
        for (int i = 0; i < sorted.Count - 1; i++)
        {
            for (int j = i + 1; j < sorted.Count; j++)
            {
                if (sorted[j].Value > sorted[i].Value)
                {
                    Card temp = sorted[i];
                    sorted[i] = sorted[j];
                    sorted[j] = temp;
                }
            }
        }

        // count how many of each value we have
        Dictionary<int, int> valueCounts = new Dictionary<int, int>();
        for (int i = 0; i < sorted.Count; i++)
        {
            int v = sorted[i].Value;
            if (valueCounts.ContainsKey(v))
            {
                valueCounts[v]++;
            }
            else
            {
                valueCounts[v] = 1;
            }
        }

        // find the highest count and second highest count
        int highestCount = 0;
        int secondCount = 0;
        foreach (int count in valueCounts.Values)
        {
            if (count > highestCount)
            {
                secondCount = highestCount;
                highestCount = count;
            }
            else if (count > secondCount)
            {
                secondCount = count;
            }
        }

        // check if its a flush (all same suit, need exactly 5 cards)
        bool isFlush = false;
        if (cardList.Count == 5)
        {
            Suit firstSuit = cardList[0].Suit;
            isFlush = true;
            for (int i = 1; i < cardList.Count; i++)
            {
                if (cardList[i].Suit != firstSuit)
                {
                    isFlush = false;
                    break;
                }
            }
        }

        // check if its a straight
        bool isStraight = CheckIfStraight(sorted);

        // figure out what hand type this is
        HandType handType = HandType.HighCard;
        List<Card> scoringCards = new List<Card>();

        if (isFlush && isStraight)
        {
            // royal flush needs ace at top
            if (sorted[0].Value == 14)
            {
                handType = HandType.RoyalFlush;
            }
            else
            {
                handType = HandType.StraightFlush;
            }
            // all cards score
            for (int i = 0; i < sorted.Count; i++)
            {
                scoringCards.Add(sorted[i]);
            }
        }
        else if (highestCount == 4)
        {
            handType = HandType.FourOfAKind;
            // find which value has 4 of a kind
            int fourValue = 0;
            foreach (int key in valueCounts.Keys)
            {
                if (valueCounts[key] == 4)
                {
                    fourValue = key;
                }
            }
            for (int i = 0; i < sorted.Count; i++)
            {
                if (sorted[i].Value == fourValue)
                {
                    scoringCards.Add(sorted[i]);
                }
            }
        }
        else if (highestCount == 3 && secondCount == 2)
        {
            handType = HandType.FullHouse;
            for (int i = 0; i < sorted.Count; i++)
            {
                scoringCards.Add(sorted[i]);
            }
        }
        else if (isFlush)
        {
            handType = HandType.Flush;
            for (int i = 0; i < sorted.Count; i++)
            {
                scoringCards.Add(sorted[i]);
            }
        }
        else if (isStraight)
        {
            handType = HandType.Straight;
            for (int i = 0; i < sorted.Count; i++)
            {
                scoringCards.Add(sorted[i]);
            }
        }
        else if (highestCount == 3)
        {
            handType = HandType.ThreeOfAKind;
            int threeValue = 0;
            foreach (int key in valueCounts.Keys)
            {
                if (valueCounts[key] == 3)
                {
                    threeValue = key;
                }
            }
            for (int i = 0; i < sorted.Count; i++)
            {
                if (sorted[i].Value == threeValue)
                {
                    scoringCards.Add(sorted[i]);
                }
            }
        }
        else if (highestCount == 2 && secondCount == 2)
        {
            handType = HandType.TwoPair;
            // find both pair values
            List<int> pairValues = new List<int>();
            foreach (int key in valueCounts.Keys)
            {
                if (valueCounts[key] == 2)
                {
                    pairValues.Add(key);
                }
            }
            for (int i = 0; i < sorted.Count; i++)
            {
                if (pairValues.Contains(sorted[i].Value))
                {
                    scoringCards.Add(sorted[i]);
                }
            }
        }
        else if (highestCount == 2)
        {
            handType = HandType.Pair;
            int pairValue = 0;
            foreach (int key in valueCounts.Keys)
            {
                if (valueCounts[key] == 2)
                {
                    pairValue = key;
                }
            }
            for (int i = 0; i < sorted.Count; i++)
            {
                if (sorted[i].Value == pairValue)
                {
                    scoringCards.Add(sorted[i]);
                }
            }
        }
        else
        {
            // high card, only the highest card scores
            handType = HandType.HighCard;
            scoringCards.Add(sorted[0]);
        }

        // build the result object
        int typeIndex = (int)handType;
        HandResult result = new HandResult();
        result.Type = handType;
        result.BaseChips = chipValues[typeIndex];
        result.BaseMult = multValues[typeIndex];
        result.ScoringCards = scoringCards;
        return result;
    }

    // helper function to check if the sorted hand is a straight
    private static bool CheckIfStraight(List<Card> sortedCards)
    {
        if (sortedCards.Count < 5)
        {
            return false;
        }

        // check normal straight
        bool normalStraight = true;
        for (int i = 0; i < sortedCards.Count - 1; i++)
        {
            if (sortedCards[i].Value - 1 != sortedCards[i + 1].Value)
            {
                normalStraight = false;
                break;
            }
        }

        // check ace low straight (A 2 3 4 5)
        bool aceLowStraight = false;
        if (sortedCards[0].Value == 14 &&
            sortedCards[1].Value == 5 &&
            sortedCards[2].Value == 4 &&
            sortedCards[3].Value == 3 &&
            sortedCards[4].Value == 2)
        {
            aceLowStraight = true;
        }

        if (normalStraight == true || aceLowStraight == true)
        {
            return true;
        }
        return false;
    }
}
