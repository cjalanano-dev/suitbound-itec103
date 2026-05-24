using Godot;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Text.RegularExpressions;

public enum SkirmishType { Small, Big, Boss }

public partial class GameManager : Node
{
	[Export] public PackedScene CardScene { get; set; }
	[Export] public Control CardArea { get; set; }
	[Export] public Button PlayButton { get; set; }
	[Export] public Button DiscardButton { get; set; }
	
	// --- BACKGROUNDS ---
	[Export] public TextureRect BackgroundTexture { get; set; }
	[Export] public Godot.Collections.Array<Texture2D> NormalBackgrounds { get; set; }
	[Export] public Godot.Collections.Array<Texture2D> BossBackgrounds { get; set; }
	
	// --- RIFT SPECIFIC UI ---
	[Export] public Button RiftButton { get; set; }
	[Export] public Label RiftCountLabel { get; set; }
	[Export] public Control RiftModal { get; set; }
	[Export] public VBoxContainer RiftGrid { get; set; }
	[Export] public Button CloseModalButton { get; set; }
	
	[Export] public Label HandTypeLabel { get; set; }
	[Export] public Label TargetScoreLabel { get; set; }
	[Export] public Label CurrentScoreLabel { get; set; }
	[Export] public Label BaseChipsLabel { get; set; }
	[Export] public Label MultLabel { get; set; }
	[Export] public Label PlaysLabel { get; set; }
	[Export] public Label DiscardsLabel { get; set; }
	[Export] public Label RoundNameLabel { get; set; } 
	[Export] public Label BossEffectLabel { get; set; }
	[Export] public Label DeckCountLabel { get; set; }
	[Export] public Label ActiveEffectsLabel { get; set; } 
	
	[Export] public Label CoinsLabel { get; set; }
	public int playerCoins { get; private set; } = 0;
	public int ArcanaTokens { get; private set; } = 0;
	
	public void AddCoins(int amount)
	{
		playerCoins += amount;
		UpdateCoinsUI();
	}
	
	public void AddArcanaToken(int amount)
	{
		ArcanaTokens += amount;
	}
	
	public void AddDiscards(int amount)
	{
		discardsRemaining += amount;
		UpdateActionLabels();
	}

	public void CloneAndAddCardToDeck(Card template)
	{
		Card clone = new Card(template.Suit, template.Value);
		deck.AddCard(clone);
		deck.Shuffle();
	}
	
	// --- TAVERN / SHOP UI ---
	[Export] public Control TavernUI { get; set; }
	[Export] public GridContainer ShopGrid { get; set; }
	[Export] public Button LeaveTavernButton { get; set; }
	[Export] public Label TavernCoinsLabel { get; set; }
	[Export] public GridContainer TavernArcanaGrid { get; set; }
	[Export] public Label TavernDeckCountLabel { get; set; }
	
	// We will track the player's active permanent Arcana here
	private List<string> activeArcana = new List<string>();

	[Export] public GridContainer ArcanaGrid { get; set; }
	[Export] public int TargetScore { get; set; } = 500; 

	// --- NEW ARTIFACT MANAGER ---
	public ArtifactManager Artifacts = new ArtifactManager();

	// these call the artifact manager to check for arcana bonuses
	public int MaxHandSize
	{
		get { return Artifacts.GetMaxHandSize(8); }
	}
	public int MaxPlays
	{
		get { return Artifacts.GetMaxPlays(4); }
	}
	public int MaxDiscards
	{
		get { return Artifacts.GetMaxDiscards(4); }
	}
	[Export] public Control PlayedArea { get; set; } 
	[Export] public Control GameOverScreen { get; set; }
	[Export] public Label GameOverReasonLabel { get; set; }
	[Export] public Button ReturnToMenuButton { get; set; }
	[Export] public Button RestartButton { get; set; }

	// --- WIN SCREEN ---
	[Export] public Control WinScreen { get; set; }
	[Export] public Label WinStatsLabel { get; set; }
	[Export] public Button WinMenuButton { get; set; }
	
	private BossType activeBoss = BossType.None;
	private int baseTargetScore = 500;
	private int currentRound = 1;
	private int maxRounds = 8;
	private SkirmishType currentSkirmish = SkirmishType.Small;
	private int[] roundBaseScores = { 300, 800, 2000, 5000, 11000, 20000, 35000, 50000 };
	private List<Card> riftPile = new List<Card>();
	private int currentScore = 0;
	private int playsRemaining;
	private int discardsRemaining;
	private Deck deck = new Deck();
	private List<Card> hand = new List<Card>();

	// reference to the background swirl shader so we can animate it at runtime
	private ShaderMaterial swirlMaterial = null;

	// shared floating tooltip panel shown when hovering an arcana card on the HUD
	private PanelContainer arcanaTooltip = null;
	private Label arcanaTooltipLabel = null;

	private int sLevel = 0; 
	private int hLevel = 0; 
	private int dLevel = 0; 
	private int cLevel = 0; 
	private int pFree = 0;
	private int hMult = 1;


	private void UpdateActiveEffectsUI()
	{
		if (ActiveEffectsLabel == null) return;
		string txt = "";
		bool any = false;

		if (sLevel > 0)
		{
			if(sLevel == 1) txt += "The Void (-25% Target Score)\n";
			else txt += "Deep Void (-35% Target)\n";
			any = true;
		}
		if (pFree > 0)
		{
			txt += "The Pulse (" + pFree + " Free Plays Left)\n";
			any = true;
		}
		if (dLevel > 0)
		{
			if(dLevel == 1) txt += "The Package (+15% Scored)\n";
			else txt += "Deep Package (+25% Scored)\n";
			any = true;
		}
		if (cLevel > 0)
		{
			txt += "The Hammer (x" + hMult + " Base Mult)\n";
			any = true;
		}

		if (any == false) { txt += "None"; }
		ActiveEffectsLabel.Text = txt;
	}

	private void UpdateActionLabels()
	{
		if (PlaysLabel != null) PlaysLabel.Text = "Plays: " + playsRemaining;
		if (DiscardsLabel != null) DiscardsLabel.Text = "Discards: " + discardsRemaining;
		UpdateActiveEffectsUI(); 
	}
	
	private void UpdateCoinsUI()
	{
		if (CoinsLabel != null) 
		{
			CoinsLabel.Text = $"Coins: ${playerCoins}";
		}
	}
	
	private void UpdateRiftCounter()
	{
		if (RiftButton != null) RiftButton.Text = "";
		if (RiftCountLabel != null) RiftCountLabel.Text = $"Rift: {riftPile.Count} Cards";
		if (DeckCountLabel != null) DeckCountLabel.Text = "DECK (" + deck.Count + ")";
		
		int totalCards = deck.Count + riftPile.Count + hand.Count;
		if (TavernDeckCountLabel != null) TavernDeckCountLabel.Text = $"Deck: {deck.Count}/{totalCards}";
	}
	
	public override void _Ready()
	{
		AudioManager.Instance.PlayNormalMusic();

		// grab the swirl material from the BackgroundSwirl ColorRect
		ColorRect swirlNode = GetNodeOrNull<ColorRect>("BackgroundSwirl");
		if (swirlNode != null && swirlNode.Material is ShaderMaterial sm)
		{
			swirlMaterial = sm;
		}

		currentRound = 1;
		currentSkirmish = SkirmishType.Small;
		TargetScore = CalculateTargetScore(currentRound, currentSkirmish);
		playsRemaining = MaxPlays;
		discardsRemaining = MaxDiscards;
		currentScore = 0;
		UpdateActionLabels();
		UpdateActiveEffectsUI();
		UpdateCoinsUI();
		
		if (RoundNameLabel != null) RoundNameLabel.Text = "Round " + currentRound + " - " + currentSkirmish + " Skirmish";
		if (BossEffectLabel != null) BossEffectLabel.Text = "Standard Rules";
		if (TargetScoreLabel != null) TargetScoreLabel.Text = "Target: " + TargetScore;
		if (CurrentScoreLabel != null) CurrentScoreLabel.Text = "Score: " + currentScore;
		if (HandTypeLabel != null) HandTypeLabel.Text = "Hand: ???";
		if (BaseChipsLabel != null) BaseChipsLabel.Text = "0";
		if (MultLabel != null) MultLabel.Text = "0";

		deck.GenerateDeck();
		deck.Shuffle();
		UpdateRiftCounter();
		DrawHand();

		if (PlayButton != null) PlayButton.Pressed += OnPlayButtonPressed;
		if (DiscardButton != null) DiscardButton.Pressed += OnDiscardButtonPressed;
		if (RiftButton != null) RiftButton.Pressed += OpenRiftModal;
		if (CloseModalButton != null) CloseModalButton.Pressed += CloseRiftModal;
		
		if (LeaveTavernButton != null) LeaveTavernButton.Pressed += CloseTavern;
		if (TavernUI != null) TavernUI.Visible = false; // Ensure it's hidden on boot
		
		if (ReturnToMenuButton != null)
		{
			ReturnToMenuButton.Pressed += GoToMainMenu;
		}
		if (RestartButton != null)
		{
			RestartButton.Pressed += RestartGame;
		}
		if (WinMenuButton != null)
		{
			WinMenuButton.Pressed += GoToMainMenu;
		}
		Button winRestartButton = WinScreen?.GetNodeOrNull<Button>("CenterContainer/VBoxContainer/ButtonRow/WinRestartButton");
		if (winRestartButton != null)
		{
			winRestartButton.Pressed += RestartGame;
		}
	}

	private void GoToMainMenu()
	{
		GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
	}

	private void RestartGame()
	{
		GetTree().ChangeSceneToFile("res://Scenes/main.tscn");
	}

	// advance the swirl shader time every frame so it animates continuously
	public override void _Process(double delta)
	{
		if (swirlMaterial != null)
		{
			float t = (float)swirlMaterial.GetShaderParameter("spin_time");
			swirlMaterial.SetShaderParameter("spin_time", t + (float)delta);
		}
	}

	private void StartNextRound()
	{
		if (currentSkirmish == SkirmishType.Small) { currentSkirmish = SkirmishType.Big; }
		else if (currentSkirmish == SkirmishType.Big) { currentSkirmish = SkirmishType.Boss; }
		else if (currentSkirmish == SkirmishType.Boss)
		{
			currentRound++;
			currentSkirmish = SkirmishType.Small;
			
			// New round started! Replenish the deck from the rift.
			foreach(Card c in riftPile) { deck.AddCard(c); }
			riftPile.Clear();
			GD.Print("NEW ROUND: Rift emptied, Deck fully replenished!");
		}
		if (currentSkirmish == SkirmishType.Boss) 
		{
			activeBoss = (BossType)GD.RandRange(1, 8);
			AudioManager.Instance.PlayBossMusic();
			
			if (BackgroundTexture != null && BossBackgrounds != null && BossBackgrounds.Count > 0)
			{
				BackgroundTexture.Texture = BossBackgrounds[GD.RandRange(0, BossBackgrounds.Count - 1)];
			}
		}
		else 
		{
			activeBoss = BossType.None;
			AudioManager.Instance.PlayNormalMusic();
			
			if (BackgroundTexture != null && NormalBackgrounds != null && NormalBackgrounds.Count > 0)
			{
				BackgroundTexture.Texture = NormalBackgrounds[GD.RandRange(0, NormalBackgrounds.Count - 1)];
			}
		}

		if (BossEffectLabel != null) 
		{
			BossEffectLabel.Text = BossManager.GetDescription(activeBoss);
		}

		if (currentRound > maxRounds)
		{
			GD.Print("=================================");
			GD.Print("YOU SURVIVED ALL 8 ROUNDS! YOU WIN!");
			GD.Print("=================================");
			ShowVictory();
			return; 
		}

		TargetScore = CalculateTargetScore(currentRound, currentSkirmish);
		currentScore = 0;
		playsRemaining = MaxPlays;
		discardsRemaining = MaxDiscards;

		foreach (Card c in hand) { deck.AddCard(c); }
		hand.Clear();
		
		sLevel = 0;
		hLevel = 0;
		dLevel = 0;
		cLevel = 0;
		pFree = 0;
		hMult = 1; 

		foreach (CardNode cardNode in CardArea.GetChildren()) { cardNode.QueueFree(); }

		deck.Shuffle();
		UpdateRiftCounter();
		DrawHand();

		UpdateActionLabels();
		UpdateActiveEffectsUI();
		
		if (TargetScoreLabel != null) TargetScoreLabel.Text = "Target: " + TargetScore;
		if (CurrentScoreLabel != null) CurrentScoreLabel.Text = "Score: " + currentScore;
		if (RoundNameLabel != null) RoundNameLabel.Text = "Round " + currentRound + " - " + currentSkirmish + " Skirmish";

		GD.Print("--- NEW SKIRMISH START --- Target: " + TargetScore + " | Deck HP: " + deck.Count);
		CheckRiftThresholds();
	}

	private async void OnPlayButtonPressed()
	{
		if (playsRemaining <= 0 && pFree <= 0) 
		{
			GD.Print("You have no plays left!");
			return;
		}

		List<Card> sCards = new List<Card>();
		List<CardNode> toRem = new List<CardNode>();

		foreach (CardNode n in CardArea.GetChildren())
		{
			if (n.IsSelected == true)
			{
				sCards.Add(n.CardData);
				toRem.Add(n);
			}
		}

		if (sCards.Count > 0 && sCards.Count <= 5)
		{
			HandResult res = HandEvaluator.Evaluate(sCards);
			int hs = CalculateHandScore(res);

			bool overridePlay = false;
			if (Artifacts.ShouldHierophantOverride(res.Type))
			{
				hs = 0;
				overridePlay = true;
				GD.Print("ARCANA: The Hierophant activated! High Card scores 0 points and consumes 0 Plays.");
			} 
		
			Tween tw = CreateTween();
			tw.SetParallel(true); 
			Vector2 tc = PlayedArea.GlobalPosition + (PlayedArea.Size / 2);
			float sp = 80f; 
			float sx = tc.X - ((toRem.Count - 1) * sp / 2);

			for (int i = 0; i < toRem.Count; i++)
			{
				CardNode cn = toRem[i];
				Vector2 startPos = cn.GlobalPosition;
				cn.GetParent().RemoveChild(cn);
				AddChild(cn); 
				cn.GlobalPosition = startPos;
				cn.RotationDegrees = 0; // Reset fan rotation before flying to center
				cn.PivotOffset = Vector2.Zero;
				Vector2 fPos = new Vector2(sx + (i * sp) - (cn.Size.X / 2), tc.Y - (cn.Size.Y / 2));
				tw.TweenProperty(cn, "global_position", fPos, 0.4f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
			}
			await ToSignal(tw, Tween.SignalName.Finished);

			float currentPitch = 1.0f; 

			for (int i = 0; i < toRem.Count; i++)
			{
				CardNode cn = toRem[i];
				if (res.ScoringCards.Contains(cn.CardData))
				{
					int v = cn.CardData.Value;
					if (v >= 11 && v <= 13) { v = 10; }
					if (v == 14) { v = 11; }

					Label lbl = new Label();
					lbl.Text = "+" + v;
					lbl.AddThemeColorOverride("font_color", new Color("4da6ff")); 
					lbl.AddThemeColorOverride("font_outline_color", new Color("000000"));
					lbl.AddThemeConstantOverride("outline_size", 4);
					lbl.AddThemeFontSizeOverride("font_size", 32);
					AddChild(lbl);
					lbl.GlobalPosition = new Vector2(cn.GlobalPosition.X + (cn.Size.X / 3), cn.GlobalPosition.Y - 20);
					
					AudioManager.Instance.PlayScoreTick(currentPitch);
					currentPitch += 0.15f;
					
					Tween tw2 = CreateTween();
					tw2.SetParallel(true);
					tw2.TweenProperty(lbl, "global_position", new Vector2(lbl.GlobalPosition.X, lbl.GlobalPosition.Y - 50), 0.6f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
					tw2.TweenProperty(lbl, "modulate:a", 0f, 0.6f); 

					Tween b = CreateTween();
					b.TweenProperty(cn, "position", new Vector2(cn.Position.X, cn.Position.Y - 15), 0.1f).SetTrans(Tween.TransitionType.Bounce);
					b.Chain().TweenProperty(cn, "position", new Vector2(cn.Position.X, cn.Position.Y), 0.1f);
					await ToSignal(GetTree().CreateTimer(0.3f), SceneTreeTimer.SignalName.Timeout);
					lbl.QueueFree(); 
				}
				else { cn.Modulate = new Color(0.4f, 0.4f, 0.4f); }
			}
			await ToSignal(GetTree().CreateTimer(0.3f), SceneTreeTimer.SignalName.Timeout);

			currentScore += hs;
			if (hs >= 10000) TriggerScreenShake(10f, 0.3f);
			
			// Fire Arcana events (like Death healing the deck)
			Artifacts.OnHandScored(res, this);
			
			if (!overridePlay)
			{
				if (pFree > 0)
				{
					pFree--;
					GD.Print("PULSE ACTIVE: Play refunded! (" + pFree + " free plays left)");
				}
				else { playsRemaining--; }
			}
			
			UpdateActionLabels();
			
			if (HandTypeLabel != null) HandTypeLabel.Text = res.Type.ToString();
			if (BaseChipsLabel != null) BaseChipsLabel.Text = res.BaseChips.ToString();
			if (CurrentScoreLabel != null) CurrentScoreLabel.Text = "Score: " + currentScore;

			foreach (var n in toRem)
			{
				Card c = n.CardData;
				hand.Remove(c);
				
				if (activeBoss == BossType.Reflection)
					riftPile.Add(c); 
				else if (activeBoss == BossType.Purist && !res.ScoringCards.Contains(c))
					riftPile.Add(c); 
				else
					deck.AddCard(c); 
					
				n.QueueFree(); 
			}
			
			if (activeBoss == BossType.Anchor && hand.Count > sCards.Count)
			{
				// find the highest value card NOT in the played cards and send it to the rift
				Card highestUnplayed = null;
				for (int idx = 0; idx < hand.Count; idx++)
				{
					bool wasPlayed = false;
					for (int j = 0; j < sCards.Count; j++)
					{
						if (hand[idx] == sCards[j]) { wasPlayed = true; break; }
					}
					if (wasPlayed == false)
					{
						if (highestUnplayed == null || hand[idx].Value > highestUnplayed.Value)
						{
							highestUnplayed = hand[idx];
						}
					}
				}
				if (highestUnplayed != null)
				{
					hand.Remove(highestUnplayed);
					riftPile.Add(highestUnplayed);
					// find and remove its visual node too
					foreach (CardNode cardVisual in CardArea.GetChildren())
					{
						if (cardVisual.CardData == highestUnplayed)
						{
							cardVisual.QueueFree();
							break;
						}
					}
				}
			}

			if (activeBoss == BossType.Taxidermist && sCards.Count < 5)
			{
				int m = 5 - sCards.Count;
				for (int j = 0; j < m; j++)
				{
					Card bld = deck.Draw();
					if (bld == null && Artifacts.TryDeathDefiance(this)) bld = deck.Draw();
					if (bld != null) { riftPile.Add(bld); }
					else { TriggerBleedOut(); break; }
				}
			}

			if (activeBoss == BossType.Siphon)
			{
				int rm = 0;
				while(riftPile.Count > 0 && rm < 2)
				{
					deck.AddCard(riftPile[0]);
					riftPile.RemoveAt(0);
					rm++;
				}
			}
			
			deck.Shuffle(); 
			UpdateRiftCounter();
			DrawHand();
			CheckWinCondition();
			UpdateLiveScan(); 
		}
	}

	private async void OnDiscardButtonPressed()
	{
		if (discardsRemaining <= 0)
		{
			GD.Print("You have no discards left!");
			return;
		}

		List<CardNode> toRem = new List<CardNode>();
		foreach (CardNode cn in CardArea.GetChildren())
		{
			if (cn.IsSelected == true) { toRem.Add(cn); }
		}

		if (activeBoss == BossType.Hoarder && toRem.Count > 3)
		{
			GD.Print("HOARDER: Max 3 cards per discard!");
			return; 
		}

		if (toRem.Count > 0)
		{
			if (toRem.Count == 5)
			{
				// build a list of just the card data to evaluate
				List<Card> discardedCardData = new List<Card>();
				for (int i = 0; i < toRem.Count; i++)
				{
					discardedCardData.Add(toRem[i].CardData);
				}
				HandResult discardResult = HandEvaluator.Evaluate(discardedCardData);

				if (discardResult.Type == HandType.RoyalFlush)
				{
					// check if we have enough cards in the rift and all 4 suits
					bool hasEnoughCards = riftPile.Count >= Artifacts.GetSeveranceThreshold();
					bool hasHearts = false;
					bool hasClubs = false;
					bool hasDiamonds = false;
					bool hasSpades = false;
					for (int i = 0; i < riftPile.Count; i++)
					{
						if (riftPile[i].Suit == Suit.Hearts) { hasHearts = true; }
						if (riftPile[i].Suit == Suit.Clubs) { hasClubs = true; }
						if (riftPile[i].Suit == Suit.Diamonds) { hasDiamonds = true; }
						if (riftPile[i].Suit == Suit.Spades) { hasSpades = true; }
					}

					if (hasEnoughCards && hasHearts && hasClubs && hasDiamonds && hasSpades)
					{
						TriggerSeverance(toRem);
						return;
					}
				}
			}

			discardsRemaining--;
			UpdateActionLabels();
			

			// 1. Create the Vacuum Animation
			Tween riftTween = CreateTween();
			riftTween.SetParallel(true); 

			// Find the center of the Rift button on the screen
			Vector2 riftTargetPos = RiftButton.GlobalPosition + (RiftButton.Size / 2);

			for (int i = 0; i < toRem.Count; i++)
			{
				CardNode node = toRem[i];
				
				// Pop the card out of the container so it can fly freely
				Vector2 startPos = node.GlobalPosition;
				node.GetParent().RemoveChild(node);
				AddChild(node);
				node.GlobalPosition = startPos;

				// The Vacuum Effect: Fly to Rift, shrink to 0, and spin rapidly
				riftTween.TweenProperty(node, "global_position", riftTargetPos, 0.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
				riftTween.TweenProperty(node, "scale", Vector2.Zero, 0.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
				riftTween.TweenProperty(node, "rotation_degrees", 360f, 0.5f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
			}

			// 2. Wait for the animation to finish before actually deleting the data
			await ToSignal(riftTween, Tween.SignalName.Finished);
			
			AudioManager.Instance.PlayRiftThud();

			foreach (var n in toRem)
			{
				hand.Remove(n.CardData);
				
				if (activeBoss == BossType.Reflection)
				{
					deck.AddCard(n.CardData); 
				}
				else if (activeBoss == BossType.Aristocrat && n.CardData.Value <= 9)
				{
					deck.AddCard(n.CardData); 
				}
				else
				{
					riftPile.Add(n.CardData); 
				}
				n.QueueFree();
			}

			if (activeBoss == BossType.Cascade)
			{
				for(int i = 0; i < 2; i++)
				{
					Card bld = deck.Draw();
					if (bld == null && Artifacts.TryDeathDefiance(this)) bld = deck.Draw();
					if (bld != null) { riftPile.Add(bld); }
					else { TriggerBleedOut(); break; }
				}
			}
			
			UpdateRiftCounter();
			CheckRiftThresholds(); 
			DrawHand();
			UpdateLiveScan(); 
		}
	}

	private void CheckRiftThresholds()
	{
		int sc = Artifacts.CountSuitForThreshold(riftPile, Suit.Spades);
		int hc = Artifacts.CountSuitForThreshold(riftPile, Suit.Hearts);
		int dc = Artifacts.CountSuitForThreshold(riftPile, Suit.Diamonds);
		int cc = Artifacts.CountSuitForThreshold(riftPile, Suit.Clubs);

		// DYNAMIC THRESHOLDS!
		int baseReq = Artifacts.GetBaseThreshold();
		int deepReq = Artifacts.GetDeepThreshold();

		// figure out the resonance level for each suit (0 = none, 1 = base, 2 = deep)
		int curSLevel = 0;
		if (sc >= deepReq) { curSLevel = 2; }
		else if (sc >= baseReq) { curSLevel = 1; }

		int curHLevel = 0;
		if (hc >= deepReq) { curHLevel = 2; }
		else if (hc >= baseReq) { curHLevel = 1; }

		int curDLevel = 0;
		if (dc >= deepReq) { curDLevel = 2; }
		else if (dc >= baseReq) { curDLevel = 1; }

		int curCLevel = 0;
		if (cc >= deepReq) { curCLevel = 2; }
		else if (cc >= baseReq) { curCLevel = 1; }

		if (curSLevel > sLevel)
		{
			if (curSLevel == 1) 
			{
				TargetScore = (int)(TargetScore * 0.75f);
				GD.Print("THE VOID (BASE): Target reduced by 25%! (SCRY EVENT PENDING)");
			}
			else if (curSLevel == 2) 
			{
				float cut = 0.65f;
				if(sLevel == 1) cut = 0.90f;
				TargetScore = (int)(TargetScore * cut);
				GD.Print("THE VOID (DEEP): Target reduced by 35% total!");
			}
			
			sLevel = curSLevel;
			if (TargetScoreLabel != null) TargetScoreLabel.Text = "Target: " + TargetScore;
			CheckWinCondition(); 
		}

		if (curHLevel > hLevel)
		{
			if (curHLevel == 1) 
			{
				pFree += 3;
				GD.Print("THE PULSE (BASE): +3 Free Plays!");
			}
			else if (curHLevel == 2) 
			{
				if(hLevel == 1) pFree += 2; else pFree += 5;
				GD.Print("THE PULSE (DEEP): +5 Free Plays total!");
			}
			hLevel = curHLevel;
		}

		if (curDLevel > dLevel)
		{
			int b = 0;
			if (curDLevel == 1) 
			{
				b = (int)(TargetScore * 0.15f);
				AddArcanaToken(1); // THE PACKAGE (BASE): bonus score and 1 arcana token
				GD.Print("THE PACKAGE (BASE): +" + b + " Points & +1 Arcana Token!");
			}
			else if (curDLevel == 2) 
			{
				float p = 0.25f;
				if(dLevel == 1) p = 0.10f;
				b = (int)(TargetScore * p);
				AddArcanaToken(2); // THE PACKAGE (DEEP): bigger bonus and 2 arcana tokens
				GD.Print("THE PACKAGE (DEEP): +" + b + " Points & +2 Arcana Tokens!");
			}
			
			currentScore += b;
			dLevel = curDLevel;
			if (CurrentScoreLabel != null) CurrentScoreLabel.Text = "Score: " + currentScore;
			CheckWinCondition();
		}

		if (curCLevel > cLevel)
		{
			if (curCLevel == 1) 
			{
				hMult = 10;
				GD.Print("THE HAMMER (BASE): All hands have x10 Mult!");
			}
			else if (curCLevel == 2) 
			{
				hMult = 15;
				GD.Print("THE HAMMER (DEEP): All hands have x15 Mult!");
			}
			
			cLevel = curCLevel;
			UpdateLiveScan(); 
		}
		
		UpdateActiveEffectsUI();
	}

	private async void TriggerSeverance(List<CardNode> sac)
	{
		GD.Print("!!! SEVERANCE PACKAGE DEPLOYED !!!");
		TriggerScreenShake(30f, 0.8f);
		AudioManager.Instance.PlaySeverance();

		// spike the swirl to maximum chaos, then ease back
		if (swirlMaterial != null)
		{
			swirlMaterial.SetShaderParameter("spin_amount", 0.9f);
			swirlMaterial.SetShaderParameter("contrast", 4.5f);
		}
		
		if (PlayButton != null) PlayButton.Disabled = true;
		if (DiscardButton != null) DiscardButton.Disabled = true;

		foreach (var n in sac)
		{
			hand.Remove(n.CardData);
			n.QueueFree(); 
		}
		
		currentScore = TargetScore * 5; 
		
		if (CurrentScoreLabel != null) 
		{
			CurrentScoreLabel.Text = "Score: SEVERED";
			CurrentScoreLabel.AddThemeColorOverride("font_color", new Color(1, 0, 0)); 
		}

		await ToSignal(GetTree().CreateTimer(1.5f), SceneTreeTimer.SignalName.Timeout);

		// ease swirl back to resting state
		if (swirlMaterial != null)
		{
			swirlMaterial.SetShaderParameter("spin_amount", 0.3f);
			swirlMaterial.SetShaderParameter("contrast", 2.0f);
		}
		
		if (PlayButton != null) PlayButton.Disabled = false;
		if (DiscardButton != null) DiscardButton.Disabled = false;
		if (CurrentScoreLabel != null) CurrentScoreLabel.RemoveThemeColorOverride("font_color");

		UpdateRiftCounter();
		DrawHand();
		CheckWinCondition();
	}

	private void TriggerBleedOut()
	{
		GD.Print("=============================");
		GD.Print("YOU BLED OUT! NO CARDS LEFT!");
		GD.Print("GAME OVER");
		GD.Print("=============================");
		
		if (PlayButton != null) PlayButton.Disabled = true;
		if (DiscardButton != null) DiscardButton.Disabled = true;

		int shortfall = TargetScore - currentScore;
		string skirmishName = $"Round {currentRound} — {currentSkirmish} Skirmish";
		string bossLine = activeBoss != BossType.None 
			? $"\n{BossManager.GetDescription(activeBoss)}" 
			: "";

		string msg = $"{skirmishName}{bossLine}\n\n"
			+ $"Score: {currentScore} / {TargetScore}   (Short by {shortfall})\n"
			+ $"Cards burned to the Rift: {riftPile.Count}\n\n"
			+ "The Rift devoured your last card.\nThere was nothing left to play.";
		
		ShowGameOver("THE RIFT CONSUMED YOU", msg);
	}

	public void ExhumeCards(int amount)
	{
		int recovered = 0;
		while (riftPile.Count > 0 && recovered < amount)
		{
			// Pull from the bottom (oldest) of the Rift and put it back in the deck
			deck.AddCard(riftPile[0]);
			riftPile.RemoveAt(0);
			recovered++;
		}
		
		deck.Shuffle();
		UpdateRiftCounter();
		CheckRiftThresholds(); // Because taking cards out might turn off a Resonance!
	}

	private int CalculateHandScore(HandResult r)
	{
		int bc = 0;
		foreach (Card c in r.ScoringCards)
		{
			int v = c.Value;
			if (v >= 11 && v <= 13) { v = 10; }
			if (v == 14) { v = 11; }
			bc += v;
			bc += Artifacts.GetEmperorChipBonus(c); // Emperor: face cards double their chips
		}

		int tc = r.BaseChips + bc;
		
		int am = r.BaseMult;
		if (cLevel > 0) am = hMult;
		
		am += Artifacts.GetJusticeMult(r.ScoringCards); // Justice: +2 per Club scored
		
		int arcanaBonusMult = Artifacts.GetBonusMultiplier(riftPile.Count);
		
		return tc * (am + arcanaBonusMult);
	}
	
	private int CalculateTargetScore(int r, SkirmishType s)
	{
		int i = Mathf.Clamp(r - 1, 0, roundBaseScores.Length - 1);
		int bs = roundBaseScores[i];

		if (s == SkirmishType.Small) return bs; 
		if (s == SkirmishType.Big) return (int)(bs * 1.5f); 
		if (s == SkirmishType.Boss) return bs * 2; 

		return bs;
	}

	private void CheckWinCondition()
	{
		if (currentScore >= TargetScore)
		{
			// --- COIN PAYOUT CALCULATION (Starvation Economy) ---
			int basePayout = 3; // Nerfed from 5 — survival is not a reward
			int efficiency = playsRemaining + discardsRemaining + pFree;
			int overkill = (currentScore - TargetScore) / 100;
			
			int coinsEarned = basePayout + efficiency + overkill;
			AddCoins(coinsEarned);
			
			Artifacts.OnSkirmishEnded(this, riftPile);
			
			GD.Print("=============================");
			GD.Print($"SKIRMISH CLEARED! EARNED ${coinsEarned}");
			GD.Print($"(Base: $3 | Efficiency: ${efficiency} | Overkill: ${overkill})");
			GD.Print("=============================");
			
			OpenTavern();
		}
		else if (playsRemaining <= 0 && pFree <= 0)
		{
			GD.Print("=============================");
			GD.Print("GAME OVER! NOT ENOUGH POINTS!");
			GD.Print("=============================");
			
			if (PlayButton != null) PlayButton.Disabled = true;
			if (DiscardButton != null) DiscardButton.Disabled = true;

			int shortfall = TargetScore - currentScore;
			int percentReached = TargetScore > 0 ? (int)((float)currentScore / TargetScore * 100) : 0;
			string skirmishName = "Round " + currentRound + " - " + currentSkirmish + " Skirmish";
			string bossLine = "";
			if (activeBoss != BossType.None)
			{
				bossLine = "\nBoss: " + BossManager.GetDescription(activeBoss);
			}
			string riftLine = "";
			if (riftPile.Count > 0)
			{
				riftLine = "Cards lost to the Rift: " + riftPile.Count;
			}
			else
			{
				riftLine = "The Rift remained empty.";
			}
			string closeLine = "";
			if (percentReached >= 90)
			{
				closeLine = "You were so close. The Rift took everything.";
			}
			else if (percentReached >= 60)
			{
				closeLine = "A decent run. But the Rift does not forgive.";
			}
			else
			{
				closeLine = "The Rift overwhelmed you from the start.";
			}

			string msg = skirmishName + bossLine + "\n\n"
				+ "Score: " + currentScore + " / " + TargetScore + "   (" + percentReached + "% reached, short by " + shortfall + ")\n"
				+ riftLine + "\n\n"
				+ closeLine;

			ShowGameOver("DEFEATED", msg);
		}
	}

	private async void ShowGameOver(string title, string reason)
	{
		if (GameOverScreen == null) return;
		
		await ToSignal(GetTree().CreateTimer(0.8f), SceneTreeTimer.SignalName.Timeout);

		AudioManager.Instance.PlayGameOver();

		// Update the title label if it exists
		var titleLabel = GameOverScreen.GetNodeOrNull<Label>("CenterContainer/VBoxContainer/GameOverTitle");
		if (titleLabel != null) titleLabel.Text = title;
		
		if (GameOverReasonLabel != null) GameOverReasonLabel.Text = reason;
		
		GameOverScreen.Modulate = new Color(1, 1, 1, 0);
		GameOverScreen.Visible = true;
		
		Tween fadeIn = CreateTween();
		fadeIn.TweenProperty(GameOverScreen, "modulate:a", 1.0f, 1.2f)
			.SetTrans(Tween.TransitionType.Sine);
	}

	private async void ShowVictory()
	{
		if (WinScreen == null) return;

		// Brief pause so the final Tavern close feels resolved
		await ToSignal(GetTree().CreateTimer(1.0f), SceneTreeTimer.SignalName.Timeout);

		// Stop BGM gracefully and let the moment breathe
		AudioManager.Instance.PlayGameOver();

		// build a list of arcana name strings the player owns
		int totalRiftCards = riftPile.Count;
		int ownedArcana = Artifacts.ActiveArcana.Count;
		string arcanaList = "";
		if (ownedArcana == 0)
		{
			arcanaList = "None";
		}
		else
		{
			for (int i = 0; i < Artifacts.ActiveArcana.Count; i++)
			{
				// add spaces between the capital letters so TheTower becomes The Tower
				string arcanaName = Artifacts.ActiveArcana[i].ToString();
				string spacedName = "";
				for (int c = 0; c < arcanaName.Length; c++)
				{
					if (c > 0 && char.IsUpper(arcanaName[c]))
					{
						spacedName += " ";
					}
					spacedName += arcanaName[c];
				}
				if (i > 0) { arcanaList += ", "; }
				arcanaList += spacedName;
			}
		}

		string stats =
			$"Coins remaining:   ${playerCoins}\n" +
			$"Cards in the Rift: {totalRiftCards}\n" +
			$"Arcana collected:  {ownedArcana}\n\n" +
			$"{arcanaList}";

		if (WinStatsLabel != null) WinStatsLabel.Text = stats;

		// Animate the suit icons in the WinScreen
		var suitRow = WinScreen.GetNodeOrNull<HBoxContainer>("CenterContainer/VBoxContainer/SuitRow");
		if (suitRow != null)
		{
			foreach (Node child in suitRow.GetChildren())
			{
				if (child is Label lbl)
				{
					lbl.Modulate = new Color(1, 1, 1, 0);
					Tween lt = CreateTween();
					lt.TweenProperty(lbl, "modulate:a", 1.0f, 0.6f).SetTrans(Tween.TransitionType.Sine);
					await ToSignal(GetTree().CreateTimer(0.12f), SceneTreeTimer.SignalName.Timeout);
				}
			}
		}

		WinScreen.Modulate = new Color(1, 1, 1, 0);
		WinScreen.Visible = true;

		Tween fadeIn = CreateTween();
		fadeIn.TweenProperty(WinScreen, "modulate:a", 1.0f, 1.4f)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
	}

	private async void DrawHand()
	{
		while (hand.Count < MaxHandSize)
		{
			Card dc = deck.Draw();
			if (dc == null && Artifacts.TryDeathDefiance(this)) dc = deck.Draw();
			
			if (dc != null)
			{
				hand.Add(dc);
				SpawnCardVisual(dc, hand.Count - 1);
				await ToSignal(GetTree().CreateTimer(0.07f), SceneTreeTimer.SignalName.Timeout);
			}
			else 
			{
				TriggerBleedOut();
				break;
			}
		}
		SortHand();
		
		// Apply fan after all cards are in place
		await ToSignal(GetTree().CreateTimer(0.05f), SceneTreeTimer.SignalName.Timeout);
		RefreshHandFan();
	}

	private void RefreshHandFan()
	{
		// get all the card nodes in the hand area
		List<CardNode> handCards = new List<CardNode>();
		foreach (Node child in CardArea.GetChildren())
		{
			if (child is CardNode cn)
			{
				handCards.Add(cn);
			}
		}
		int count = handCards.Count;
		if (count == 0)
		{
			return;
		}

		// how much to tilt cards at the edges
		float maxAngle = 12f;
		// how much the edges drop below center
		float arcLift = 18f;

		for (int i = 0; i < count; i++)
		{
			CardNode cardNode = handCards[i];

			// t goes from -1 (left edge) to 0 (center) to +1 (right edge)
			float t = 0f;
			if (count > 1)
			{
				t = ((float)i / (count - 1)) * 2f - 1f;
			}
			float targetRotation = t * maxAngle;
			float targetYOffset = (t * t) * arcLift; // parabola so edges drop

			// pivot from the center of the card
			cardNode.PivotOffset = cardNode.Size / 2;

			Tween fanTween = CreateTween().SetParallel(true);
			fanTween.TweenProperty(cardNode, "rotation_degrees", targetRotation, 0.25f)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			fanTween.TweenProperty(cardNode, "position:y", targetYOffset, 0.25f)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
		}
	}

	private void SpawnCardVisual(Card cd, int i)
	{
		CardNode cv = CardScene.Instantiate<CardNode>();
		CardArea.AddChild(cv);
		cv.InitializeCard(cd);

		// Deal animation: card slides up from below the screen
		cv.Modulate = new Color(1, 1, 1, 0);
		var originalY = cv.Position.Y;
		cv.Position = new Vector2(cv.Position.X, originalY + 120);

		Tween dealTween = CreateTween().SetParallel(true);
		dealTween.TweenProperty(cv, "position:y", originalY, 0.3f)
			.SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		dealTween.TweenProperty(cv, "modulate:a", 1.0f, 0.2f)
			.SetTrans(Tween.TransitionType.Sine);

		AudioManager.Instance.PlayCardSnap();
	}
	
	private void OpenRiftModal()
	{
		RiftModal.Visible = true;
		foreach (Node ch in RiftGrid.GetChildren()) { ch.QueueFree(); }

		var suits = new List<Suit> { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs };

		foreach (Suit s in suits)
		{
			var cardsOfSuit = riftPile.Where(c => c.Suit == s).OrderByDescending(c => c.Value).ToList();
			
			if (cardsOfSuit.Count == 0) continue;

			Label suitHeader = new Label();
			suitHeader.Text = $"--- {s.ToString().ToUpper()} ---";
			suitHeader.AddThemeFontSizeOverride("font_size", 24);
			
			Font pixelFont = GD.Load<Font>("res://Assets/fonts/m6x11plus.ttf");
			if (pixelFont != null)
			{
				suitHeader.AddThemeFontOverride("font", pixelFont);
			}

			if (s == Suit.Hearts || s == Suit.Diamonds)
				suitHeader.AddThemeColorOverride("font_color", new Color(1, 0.2f, 0.2f)); 
			else
				suitHeader.AddThemeColorOverride("font_color", new Color(0.2f, 0.6f, 1f)); 
				
			RiftGrid.AddChild(suitHeader);

			HFlowContainer suitContainer = new HFlowContainer();
			suitContainer.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
			suitContainer.AddThemeConstantOverride("h_separation", 10);
			suitContainer.AddThemeConstantOverride("v_separation", 10);
			RiftGrid.AddChild(suitContainer);

			foreach (Card dc in cardsOfSuit)
			{
				CardNode cv = CardScene.Instantiate<CardNode>();
				suitContainer.AddChild(cv);
				cv.InitializeCard(dc);
				cv.Scale = new Vector2(0.7f, 0.7f); 
				cv.MouseFilter = Control.MouseFilterEnum.Ignore;
			}
		}
	}

	private void CloseRiftModal()
	{
		RiftModal.Visible = false;
	}
	
	public void UpdateLiveScan()
	{
		List<Card> selectedCards = new List<Card>();
		foreach (CardNode cn in CardArea.GetChildren())
		{
			if (cn.IsSelected)
			{
				selectedCards.Add(cn.CardData);
			}
		}

		if (selectedCards.Count == 0)
		{
			if (HandTypeLabel != null) HandTypeLabel.Text = "Hand: ???";
			if (BaseChipsLabel != null) BaseChipsLabel.Text = "0";
			if (MultLabel != null) MultLabel.Text = "0";
			return;
		}

		if (selectedCards.Count <= 5)
		{
			HandResult previewResult = HandEvaluator.Evaluate(selectedCards);

			// calculate chip preview including emperor bonus
			int previewChips = previewResult.BaseChips;
			for (int i = 0; i < previewResult.ScoringCards.Count; i++)
			{
				Card c = previewResult.ScoringCards[i];
				int v = c.Value;
				if (v >= 11 && v <= 13) { v = 10; }
				if (v == 14) { v = 11; }
				previewChips += v;
				previewChips += Artifacts.GetEmperorChipBonus(c);
			}

			// calculate mult preview including hammer, justice, tower, hermit
			int previewMult = previewResult.BaseMult;
			if (cLevel > 0)
			{
				previewMult = hMult;
			}
			previewMult += Artifacts.GetJusticeMult(previewResult.ScoringCards);
			previewMult += Artifacts.GetBonusMultiplier(riftPile.Count);

			if (HandTypeLabel != null) HandTypeLabel.Text = "Hand: " + previewResult.Type.ToString();
			if (BaseChipsLabel != null) BaseChipsLabel.Text = previewChips.ToString();
			if (MultLabel != null) MultLabel.Text = previewMult.ToString();
		}
	}
	
	// Call this whenever a player buys or equips a Major Arcana
	public void UpdateArcanaUI(List<string> activeArcanaNames)
	{
		// clear old arcana cards from both grids
		if (ArcanaGrid != null)
		{
			foreach (Node child in ArcanaGrid.GetChildren())
			{
				child.QueueFree();
			}
		}
		if (TavernArcanaGrid != null)
		{
			foreach (Node child in TavernArcanaGrid.GetChildren())
			{
				child.QueueFree();
			}
		}

		// build the shared tooltip if it hasnt been created yet
		if (arcanaTooltip == null)
		{
			arcanaTooltip = BuildArcanaTooltip();
			AddChild(arcanaTooltip);
		}
		arcanaTooltip.Visible = false;

		foreach (string arcanaName in activeArcanaNames)
		{
			// parse the name string back into the enum
			Arcana arcanaEnum = Arcana.None;
			Enum.TryParse(arcanaName.Replace(" ", ""), out arcanaEnum);

			// load the card image
			string imagePath = ArtifactManager.GetImagePath(arcanaEnum);
			Texture2D arcanaTexture;
			if (imagePath != null && FileAccess.FileExists(imagePath))
			{
				arcanaTexture = GD.Load<Texture2D>(imagePath);
			}
			else
			{
				arcanaTexture = GD.Load<Texture2D>("res://icon.svg");
			}

			// get the description for the tooltip
			string description = ArtifactManager.GetDescription(arcanaEnum);

			// shared border style
			StyleBoxFlat arcanaStyle = new StyleBoxFlat();
			arcanaStyle.BgColor = new Color(0.07f, 0.04f, 0.16f);
			arcanaStyle.BorderColor = new Color(0.6f, 0.45f, 0.1f);
			arcanaStyle.BorderWidthBottom = 2;
			arcanaStyle.BorderWidthTop = 2;
			arcanaStyle.BorderWidthLeft = 2;
			arcanaStyle.BorderWidthRight = 2;
			arcanaStyle.CornerRadiusBottomLeft = 4;
			arcanaStyle.CornerRadiusBottomRight = 4;
			arcanaStyle.CornerRadiusTopLeft = 4;
			arcanaStyle.CornerRadiusTopRight = 4;

			// add to the main HUD arcana grid (with hover tooltip)
			if (ArcanaGrid != null)
			{
				PanelContainer panel = new PanelContainer();
				panel.AddThemeStyleboxOverride("panel", arcanaStyle);
				panel.MouseEntered += () =>
				{
					if (arcanaTooltipLabel != null)
					{
						arcanaTooltipLabel.Text = description;
					}
					// position tooltip below the hovered panel
					Vector2 panelPos = panel.GlobalPosition;
					arcanaTooltip.GlobalPosition = new Vector2(panelPos.X - 10, panelPos.Y + panel.Size.Y + 8);
					arcanaTooltip.Visible = true;
					// fade in
					arcanaTooltip.Modulate = new Color(1, 1, 1, 0);
					Tween tw = CreateTween();
					tw.TweenProperty(arcanaTooltip, "modulate:a", 1.0f, 0.15f);
				};
				panel.MouseExited += () =>
				{
					arcanaTooltip.Visible = false;
				};

				TextureRect visual = new TextureRect();
				visual.Texture = arcanaTexture;
				visual.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
				visual.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
				visual.CustomMinimumSize = new Vector2(60, 90);
				visual.MouseFilter = Control.MouseFilterEnum.Ignore;
				panel.AddChild(visual);
				ArcanaGrid.AddChild(panel);
			}

			// add to the tavern arcana grid (no tooltip needed there — already has labels)
			if (TavernArcanaGrid != null)
			{
				PanelContainer p2 = new PanelContainer();
				p2.AddThemeStyleboxOverride("panel", arcanaStyle);
				TextureRect visual2 = new TextureRect();
				visual2.Texture = arcanaTexture;
				visual2.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
				visual2.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
				visual2.CustomMinimumSize = new Vector2(60, 90);
				p2.AddChild(visual2);
				TavernArcanaGrid.AddChild(p2);
			}
		}
	}

	// builds the floating tooltip panel that shows arcana descriptions on hover
	private PanelContainer BuildArcanaTooltip()
	{
		StyleBoxFlat bg = new StyleBoxFlat();
		bg.BgColor = new Color(0.06f, 0.03f, 0.14f, 0.96f);
		bg.BorderColor = new Color(0.6f, 0.45f, 0.1f, 1.0f);
		bg.BorderWidthBottom = 1;
		bg.BorderWidthTop = 1;
		bg.BorderWidthLeft = 1;
		bg.BorderWidthRight = 1;
		bg.CornerRadiusBottomLeft = 6;
		bg.CornerRadiusBottomRight = 6;
		bg.CornerRadiusTopLeft = 6;
		bg.CornerRadiusTopRight = 6;

		PanelContainer tooltip = new PanelContainer();
		tooltip.AddThemeStyleboxOverride("panel", bg);
		tooltip.MouseFilter = Control.MouseFilterEnum.Ignore;
		tooltip.ZIndex = 100; // draw on top of everything

		MarginContainer margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 12);
		margin.AddThemeConstantOverride("margin_right", 12);
		margin.AddThemeConstantOverride("margin_top", 8);
		margin.AddThemeConstantOverride("margin_bottom", 8);
		tooltip.AddChild(margin);

		arcanaTooltipLabel = new Label();
		arcanaTooltipLabel.AddThemeColorOverride("font_color", new Color(0.9f, 0.85f, 1.0f));
		arcanaTooltipLabel.AddThemeFontSizeOverride("font_size", 14);
		
		Font boldFont = GD.Load<Font>("res://Assets/fonts/NotoSans-Bold.ttf");
		if (boldFont != null)
		{
			arcanaTooltipLabel.AddThemeFontOverride("font", boldFont);
		}
		
		arcanaTooltipLabel.AutowrapMode = TextServer.AutowrapMode.Off;
		arcanaTooltipLabel.MouseFilter = Control.MouseFilterEnum.Ignore;
		margin.AddChild(arcanaTooltipLabel);

		return tooltip;
	}


	private void OpenTavern()
	{
		if (TavernUI != null) TavernUI.Visible = true;
		
		if (TavernCoinsLabel != null) 
			TavernCoinsLabel.Text = $"Wallet: ${playerCoins}";

		GD.Print("--- ENTERED THE TAVERN ---");
		
		// Clear old shop items
		if (ShopGrid != null)
		{
			foreach (Node child in ShopGrid.GetChildren()) child.QueueFree();
		}

		GenerateShopItems();
	}

	private void CloseTavern()
	{
		if (TavernUI != null) TavernUI.Visible = false;
		
		// NOW we proceed to the next battle!
		StartNextRound(); 
	}

	private int _rerollCost = 3; // Starts at $3, increases by $2 each reroll

	private void GenerateShopItems()
	{
		if (ShopGrid == null) return;
		_rerollCost = 3; // Reset on tavern open
		
		List<Arcana> allArcana = Enum.GetValues(typeof(Arcana)).Cast<Arcana>().Where(a => a != Arcana.None).ToList();
		List<Arcana> available = allArcana.Where(a => !Artifacts.ActiveArcana.Contains(a)).ToList();
		
		available = available.OrderBy(a => Guid.NewGuid()).ToList();
		List<Arcana> shopSelection = available.Take(3).ToList();
		
		// Pricing by tier
		var tierPrices = new Dictionary<Arcana, int>
		{
			// Rule Breakers (expensive — they change the game permanently)
			{ Arcana.TheWorld,      38 },
			{ Arcana.TheFool,       25 },
			{ Arcana.TheHierophant, 20 },
			{ Arcana.TheChariot,    20 },
			// Scalers
			{ Arcana.TheTower,      15 },
			{ Arcana.TheHermit,     15 },
			{ Arcana.TheEmperor,    15 },
			{ Arcana.Justice,       20 },
			// Healers
			{ Arcana.Death,         25 },
			{ Arcana.TheMoon,       20 },
			{ Arcana.TheMagician,   15 },
			{ Arcana.WheelOfFortune, 15 },
		};
		
		var availableItems = new Dictionary<string, int>();
		foreach (var a in shopSelection)
		{
			string name = Regex.Replace(a.ToString(), "([a-z])([A-Z])", "$1 $2");
			int price = tierPrices.ContainsKey(a) ? tierPrices[a] : 18;
			availableItems.Add(name, price);
		}

		foreach (var item in availableItems)
		{
			if (activeArcana.Contains(item.Key)) continue;
			
			PanelContainer cardPanel = new PanelContainer();
			StyleBoxFlat panelStyle = new StyleBoxFlat();
			panelStyle.BgColor = new Color(0.12f, 0.12f, 0.12f, 1f); // Dark grey background
			panelStyle.BorderColor = new Color(0.3f, 0.3f, 0.3f, 1f);
			panelStyle.BorderWidthBottom = 2;
			panelStyle.BorderWidthTop = 2;
			panelStyle.BorderWidthLeft = 2;
			panelStyle.BorderWidthRight = 2;
			panelStyle.CornerRadiusBottomLeft = 8;
			panelStyle.CornerRadiusBottomRight = 8;
			panelStyle.CornerRadiusTopLeft = 8;
			panelStyle.CornerRadiusTopRight = 8;
			cardPanel.AddThemeStyleboxOverride("panel", panelStyle);

			MarginContainer margin = new MarginContainer();
			margin.AddThemeConstantOverride("margin_left", 15);
			margin.AddThemeConstantOverride("margin_right", 15);
			margin.AddThemeConstantOverride("margin_top", 15);
			margin.AddThemeConstantOverride("margin_bottom", 15);
			cardPanel.AddChild(margin);

			VBoxContainer itemBox = new VBoxContainer();
			itemBox.Alignment = BoxContainer.AlignmentMode.Center;
			margin.AddChild(itemBox);
			
			TextureRect iconRect = new TextureRect();
			// Use the mapper to get the exact file path for this Arcana
			Arcana arcanaKey = Arcana.None;
			Enum.TryParse(item.Key.Replace(" ", ""), out arcanaKey);
			string imagePath = ArtifactManager.GetImagePath(arcanaKey);
			if (imagePath != null && FileAccess.FileExists(imagePath))
				iconRect.Texture = GD.Load<Texture2D>(imagePath);
			else
				iconRect.Texture = GD.Load<Texture2D>("res://icon.svg");

			iconRect.CustomMinimumSize = new Vector2(100, 150);
			iconRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
			iconRect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
			itemBox.AddChild(iconRect);

			Label nameLabel = new Label();
			nameLabel.Text = $"{item.Key}\n${item.Value}";
			nameLabel.HorizontalAlignment = HorizontalAlignment.Center;
			nameLabel.AddThemeFontSizeOverride("font_size", 16);
			nameLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			
			Font pixelFont = GD.Load<Font>("res://Assets/fonts/m6x11plus.ttf");
			if (pixelFont != null)
			{
				nameLabel.AddThemeFontOverride("font", pixelFont);
			}
			
			itemBox.AddChild(nameLabel);

			Control spacer = new Control();
			spacer.CustomMinimumSize = new Vector2(0, 10);
			itemBox.AddChild(spacer);

			Button buyButton = new Button();
			buyButton.Text = "Purchase";
			buyButton.CustomMinimumSize = new Vector2(120, 40);
			
			if (pixelFont != null)
			{
				buyButton.AddThemeFontOverride("font", pixelFont);
			}
			
			buyButton.AddThemeColorOverride("font_color", new Color(1, 0.84f, 0, 1)); // Gold text
			
			// If they don't have enough money, disable the button
			if (playerCoins < item.Value) buyButton.Disabled = true;

			// What happens when they click Buy?
			buyButton.Pressed += () => 
			{
				if (playerCoins >= item.Value)
				{
					playerCoins -= item.Value;
					activeArcana.Add(item.Key);
					
					// Register it with ArtifactManager
					if (Enum.TryParse(item.Key.Replace(" ", ""), out Arcana parsedEnum))
					{
						Artifacts.ActiveArcana.Add(parsedEnum);
					}
					
					UpdateCoinsUI();
					if (TavernCoinsLabel != null) TavernCoinsLabel.Text = $"Wallet: ${playerCoins}";
					
					GD.Print($"BOUGHT {item.Key}! Remaining Coins: ${playerCoins}");
					
					// Update the UI on the right side of the screen
					UpdateArcanaUI(activeArcana); 
					
					buyButton.Disabled = true;
					buyButton.Text = "SOLD OUT";
					buyButton.RemoveThemeColorOverride("font_color");
				}
			};

			itemBox.AddChild(buyButton);
			ShopGrid.AddChild(cardPanel);
		}

		// --- REROLL BUTTON ---
		// Sits below the offerings as its own panel
		PanelContainer rerollPanel = new PanelContainer();
		StyleBoxFlat rs = new StyleBoxFlat();
		rs.BgColor     = new Color(0.06f, 0.04f, 0.14f);
		rs.BorderColor = new Color(0.5f, 0.3f, 0.8f);
		rs.BorderWidthBottom = rs.BorderWidthTop = rs.BorderWidthLeft = rs.BorderWidthRight = 2;
		rs.CornerRadiusTopLeft = rs.CornerRadiusTopRight = rs.CornerRadiusBottomLeft = rs.CornerRadiusBottomRight = 8;
		rerollPanel.AddThemeStyleboxOverride("panel", rs);

		Button rerollButton = new Button();
		rerollButton.Text = $"REROLL OFFERINGS  (${_rerollCost})";
		rerollButton.AddThemeColorOverride("font_color", new Color(0.7f, 0.5f, 1f));
		rerollButton.AddThemeFontSizeOverride("font_size", 16);
		
		Font pixelFontMain = GD.Load<Font>("res://Assets/fonts/m6x11plus.ttf");
		if (pixelFontMain != null)
		{
			rerollButton.AddThemeFontOverride("font", pixelFontMain);
		}
		
		if (playerCoins < _rerollCost) rerollButton.Disabled = true;

		rerollButton.Pressed += () =>
		{
			if (playerCoins < _rerollCost) return;
			playerCoins -= _rerollCost;
			_rerollCost += 2; // Escalates each press
			UpdateCoinsUI();
			if (TavernCoinsLabel != null) TavernCoinsLabel.Text = $"Wallet: ${playerCoins}";
			GD.Print($"Rerolled shop! Next reroll costs ${_rerollCost}");

			// Rescue the reroll panel before clearing so it doesn't get freed
			ShopGrid.RemoveChild(rerollPanel);
			foreach (Node ch in ShopGrid.GetChildren()) ch.QueueFree();

			// Re-run item generation only (not the full method to preserve cost)
			List<Arcana> allA = Enum.GetValues(typeof(Arcana)).Cast<Arcana>().Where(a => a != Arcana.None).ToList();
			List<Arcana> avail = allA.Where(a => !Artifacts.ActiveArcana.Contains(a)).OrderBy(a => Guid.NewGuid()).Take(3).ToList();
			var tierPrices2 = new Dictionary<Arcana, int> {
				{ Arcana.TheWorld, 38 }, { Arcana.TheFool, 25 }, { Arcana.TheHierophant, 20 }, { Arcana.TheChariot, 20 },
				{ Arcana.TheTower, 15 }, { Arcana.TheHermit, 15 }, { Arcana.TheEmperor, 15 }, { Arcana.Justice, 20 },
				{ Arcana.Death, 25 }, { Arcana.TheMoon, 20 }, { Arcana.TheMagician, 15 }, { Arcana.WheelOfFortune, 15 },
			};
			foreach (var a in avail)
			{
				string nm = Regex.Replace(a.ToString(), "([a-z])([A-Z])", "$1 $2");
				int pr = tierPrices2.ContainsKey(a) ? tierPrices2[a] : 18;
				// Rebuild minimal card panel inline
				var kvp = new System.Collections.Generic.KeyValuePair<string, int>(nm, pr);
				Label miniLabel = new Label();
				miniLabel.Text = $"{nm}\n${pr}";
				miniLabel.HorizontalAlignment = HorizontalAlignment.Center;
				
				Font pixelFontSub = GD.Load<Font>("res://Assets/fonts/m6x11plus.ttf");
				if (pixelFontSub != null)
				{
					miniLabel.AddThemeFontOverride("font", pixelFontSub);
				}
				
				Button miniBuy = new Button();
				miniBuy.Text = $"Buy (${pr})";
				
				if (pixelFontSub != null)
				{
					miniBuy.AddThemeFontOverride("font", pixelFontSub);
				}
				
				if (playerCoins < pr) miniBuy.Disabled = true;
				string capturedName = nm; int capturedPrice = pr; Arcana capturedArcana = a;
				Button capturedBuy = miniBuy;
				miniBuy.Pressed += () =>
				{
					if (playerCoins >= capturedPrice)
					{
						playerCoins -= capturedPrice;
						activeArcana.Add(capturedName);
						Artifacts.ActiveArcana.Add(capturedArcana);
						UpdateCoinsUI();
						if (TavernCoinsLabel != null) TavernCoinsLabel.Text = $"Wallet: ${playerCoins}";
						UpdateArcanaUI(activeArcana);
						capturedBuy.Disabled = true;
						capturedBuy.Text = "SOLD OUT";
					}
				};
				VBoxContainer vb = new VBoxContainer();
				vb.AddChild(miniLabel);
				vb.AddChild(miniBuy);
				ShopGrid.AddChild(vb);
			}
			// Re-add reroll button with updated cost
			rerollButton.Text = $"REROLL OFFERINGS  (${_rerollCost})";
			rerollButton.Disabled = playerCoins < _rerollCost;
			ShopGrid.AddChild(rerollPanel);
		};

		rerollPanel.AddChild(rerollButton);
		ShopGrid.AddChild(rerollPanel);
	}

	private void SortHand()
	{
		hand = hand.OrderByDescending(x => x.Value).ThenBy(x => x.Suit).ToList();

		for (int i = 0; i < hand.Count; i++)
		{
			Card t = hand[i];
			foreach (CardNode vn in CardArea.GetChildren())
			{
				if (vn.CardData == t)
				{
					CardArea.MoveChild(vn, i);
					break;
				}
			}
		}
		RefreshHandFan();
	}
	private void TriggerScreenShake(float intensity, float duration)
	{
		Camera2D camera = GetViewport().GetCamera2D();
		if (camera == null) return;

		Tween shakeTween = CreateTween();
		
		// Shake back and forth rapidly
		for (int i = 0; i < 10; i++)
		{
			Vector2 randomOffset = new Vector2(
				(float)GD.RandRange(-intensity, intensity), 
				(float)GD.RandRange(-intensity, intensity)
			);
			shakeTween.TweenProperty(camera, "offset", randomOffset, duration / 10f).SetTrans(Tween.TransitionType.Bounce);
		}
		// Reset to center
		shakeTween.TweenProperty(camera, "offset", Vector2.Zero, 0.05f);
	}
}
