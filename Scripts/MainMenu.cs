using Godot;

// this is the main menu screen
public partial class MainMenu : Control
{
    [Export] public Button StartButton { get; set; }
    [Export] public Button QuitButton { get; set; }
    [Export] public TextureRect FloatingCard1 { get; set; }
    [Export] public TextureRect FloatingCard2 { get; set; }
    [Export] public Button RiftOrb { get; set; }

    // path to the main game scene
    [Export] public string GameScenePath = "res://Scenes/main.tscn";

    public override void _Ready()
    {
        // start playing the music
        AudioManager.Instance.PlayNormalMusic();

        // fade in the whole menu
        Modulate = new Color(1, 1, 1, 0);
        Tween fadeTween = CreateTween();
        fadeTween.TweenProperty(this, "modulate:a", 1f, 1.2f).SetTrans(Tween.TransitionType.Sine);

        // connect the start button
        if (StartButton != null)
        {
            StartButton.Pressed += OnStartButtonPressed;
            AddHoverAnimation(StartButton);
        }

        // connect the quit button
        if (QuitButton != null)
        {
            QuitButton.Pressed += OnQuitButtonPressed;
            AddHoverAnimation(QuitButton);
        }

        // animate the floating card on the left
        if (FloatingCard1 != null)
        {
            Tween floatTween1 = CreateTween().SetLoops();
            floatTween1.TweenProperty(FloatingCard1, "position:y", FloatingCard1.Position.Y - 28, 3.2f)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            floatTween1.TweenProperty(FloatingCard1, "position:y", FloatingCard1.Position.Y, 3.2f)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }

        // animate the floating card on the right
        if (FloatingCard2 != null)
        {
            Tween floatTween2 = CreateTween().SetLoops();
            floatTween2.TweenProperty(FloatingCard2, "position:y", FloatingCard2.Position.Y + 32, 2.7f)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            floatTween2.TweenProperty(FloatingCard2, "position:y", FloatingCard2.Position.Y, 2.7f)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }

        // animate the rift orb in the middle
        if (RiftOrb != null)
        {
            // get the glyph label inside the orb
            Label glyphLabel = RiftOrb.GetNodeOrNull<Label>("RiftLabel");
            if (glyphLabel != null)
            {
                // make the glyph pulse up and down
                Tween pulseTween = CreateTween().SetLoops();
                pulseTween.TweenProperty(glyphLabel, "scale", new Vector2(1.15f, 1.15f), 1.8f)
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
                pulseTween.TweenProperty(glyphLabel, "scale", Vector2.One, 1.8f)
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            }

            // make the orb flicker slightly
            Tween flickerTween = CreateTween().SetLoops();
            flickerTween.TweenProperty(RiftOrb, "modulate:a", 0.82f, 2.4f).SetTrans(Tween.TransitionType.Sine);
            flickerTween.TweenProperty(RiftOrb, "modulate:a", 1.0f, 2.4f).SetTrans(Tween.TransitionType.Sine);
        }

        // bob the suit icons row up and down slowly
        HBoxContainer suitRow = GetNodeOrNull<HBoxContainer>("SuitRow");
        if (suitRow != null)
        {
            Tween suitBobTween = CreateTween().SetLoops();
            suitBobTween.TweenProperty(suitRow, "position:y", suitRow.Position.Y - 6, 4.0f)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            suitBobTween.TweenProperty(suitRow, "position:y", suitRow.Position.Y, 4.0f)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }
    }

    // adds a scale animation when hovering over a button
    private void AddHoverAnimation(Button button)
    {
        button.MouseEntered += () =>
        {
            Tween hoverTween = CreateTween();
            hoverTween.TweenProperty(button, "scale", new Vector2(1.04f, 1.04f), 0.1f);
        };

        button.MouseExited += () =>
        {
            Tween hoverTween = CreateTween();
            hoverTween.TweenProperty(button, "scale", Vector2.One, 0.1f);
        };
    }

    // called when the start button is clicked
    private void OnStartButtonPressed()
    {
        // fade out then change scene
        Tween fadeTween = CreateTween();
        fadeTween.TweenProperty(this, "modulate:a", 0f, 0.5f).SetTrans(Tween.TransitionType.Sine);
        fadeTween.Finished += () =>
        {
            GetTree().ChangeSceneToFile(GameScenePath);
        };
    }

    // called when the quit button is clicked
    private void OnQuitButtonPressed()
    {
        GetTree().Quit();
    }
}
