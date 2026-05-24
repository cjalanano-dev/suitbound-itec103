using Godot;
using System;
using System.Collections.Generic;

// this class is the deck of cards
// it can generate, shuffle, and draw cards
public class Deck
{
    // the list that holds all the cards
    private List<Card> cards = new List<Card>();

    // how many cards are left in the deck
    public int Count{
        get
        {
            return cards.Count;
        }
    }

    // fills the deck with all 52 cards
    public void GenerateDeck()
    {
        // clear old cards first just in case
        cards.Clear();

        // loop through every suit
        foreach (Suit s in System.Enum.GetValues(typeof(Suit)))
        {
            // cards go from 2 to 14 (14 is ace)
            for (int i = 2; i <= 14; i++)
            {
                Card newCard = new Card(s, i);
                cards.Add(newCard);
            }
        }
    }

    // add a card back to the deck
    public void AddCard(Card c)
    {
        cards.Add(c);
    }

    // shuffle the deck using random swaps
    public void Shuffle()
    {
        Random rand = new Random();

        for (int i = 0; i < cards.Count; i++)
        {
            // pick a random index to swap with
            int randomIndex = rand.Next(0, cards.Count);

            // swap the two cards
            Card temp = cards[i];
            cards[i] = cards[randomIndex];
            cards[randomIndex] = temp;
        }
    }

    // draw the top card and remove it from the deck
    public Card Draw()
    {
        // if deck is empty return null
        if (cards.Count == 0)
        {
            return null;
        }

        // get the first card
        Card topCard = cards[0];
        cards.RemoveAt(0); // remove it from the list
        return topCard;
    }
}
