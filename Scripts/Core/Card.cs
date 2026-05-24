using Godot;
using System;

// this is the enum for suits, there are 4 suits in a deck
public enum Suit { Hearts, Diamonds, Clubs, Spades }

// this class holds info about one single card
public class Card
{
    public Suit Suit;
    public int Value; // 2-10 are normal, 11=Jack, 12=Queen, 13=King, 14=Ace

    // constructor, takes a suit and a value
    public Card(Suit s, int v)
    {
        Suit = s;
        Value = v;
    }

    // returns the name of the card rank as a string
    public string GetRankName()
    {
        if (Value == 11)
        {
            return "Jack";
        }
        else if (Value == 12)
        {
            return "Queen";
        }
        else if (Value == 13)
        {
            return "King";
        }
        else if (Value == 14)
        {
            return "Ace";
        }
        else
        {
            // for normal number cards just return the number
            return Value.ToString();
        }
    }
}
