using Godot;
using System;

// this script handles the card visuals on the board
public partial class CardNode : Control
{
    public Card CardData { get; private set; }
    public bool IsSelected { get; private set; } = false;

    // reference to the image inside the card
    private TextureRect cardImage;

    // the default y position so we can reset it
    private float defaultYPosition = 0f;

    public override void _Ready()
    {
        // get the image node
        cardImage = GetNode<TextureRect>("CardArt");
        defaultYPosition = cardImage.Position.Y;

        // connect mouse events
        this.MouseEntered += OnMouseEntered;
        this.MouseExited += OnMouseExited;
        this.GuiInput += OnGuiInput;
    }

    // sets up the card with the data and loads the image
    public void InitializeCard(Card card)
    {
        CardData = card;

        // make sure we have the image reference
        if (cardImage == null)
        {
            cardImage = GetNode<TextureRect>("CardArt");
            defaultYPosition = cardImage.Position.Y;
        }

        // build the file path for the card image
        string suitName = CardData.Suit.ToString();
        string rankName = CardData.GetRankName();
        string imagePath = "res://Assets/Cards/card_" + suitName + "_" + rankName + ".png";

        // load the image if it exists
        if (FileAccess.FileExists(imagePath))
        {
            cardImage.Texture = GD.Load<Texture2D>(imagePath);
        }
        else
        {
            GD.Print("Missing card image: " + imagePath + " - using fallback");
            cardImage.Texture = GD.Load<Texture2D>("res://icon.svg");
        }
    }

    // lift card slightly when hovering
    private void OnMouseEntered()
    {
        if (IsSelected == false)
        {
            cardImage.Position = new Vector2(cardImage.Position.X, defaultYPosition - 15);
        }
    }

    // put card back down when not hovering
    private void OnMouseExited()
    {
        if (IsSelected == false)
        {
            cardImage.Position = new Vector2(cardImage.Position.X, defaultYPosition);
        }
    }

    // handle clicking the card to select or deselect it
    private void OnGuiInput(InputEvent inputEvent)
    {
        // check if its a left mouse button click
        if (inputEvent is InputEventMouseButton mouseEvent)
        {
            if (mouseEvent.Pressed && mouseEvent.ButtonIndex == MouseButton.Left)
            {
                // count how many cards are already selected
                int selectedCount = 0;
                foreach (CardNode sibling in GetParent().GetChildren())
                {
                    if (sibling.IsSelected == true)
                    {
                        selectedCount++;
                    }
                }

                // cant select more than 5 cards
                if (IsSelected == false && selectedCount >= 5)
                {
                    GD.Print("Hand limit reached! Can only select up to 5 cards.");
                    return;
                }

                // toggle selection
                if (IsSelected == true)
                {
                    IsSelected = false;
                }
                else
                {
                    IsSelected = true;
                }

                // move card up when selected, slightly up when just hovering
                if (IsSelected == true)
                {
                    cardImage.Position = new Vector2(cardImage.Position.X, defaultYPosition - 30);
                    GD.Print("Selected: " + CardData.Value + " of " + CardData.Suit);
                }
                else
                {
                    cardImage.Position = new Vector2(cardImage.Position.X, defaultYPosition - 15);
                    GD.Print("Deselected: " + CardData.Value + " of " + CardData.Suit);
                }

                // tell the game manager to update the hand scan
                Node parentNode = GetParent();
                while (parentNode != null)
                {
                    if (parentNode is GameManager gm)
                    {
                        gm.UpdateLiveScan();
                        break;
                    }
                    parentNode = parentNode.GetParent();
                }
            }
        }
    }
}
