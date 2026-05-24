using Godot;

// this is the audio manager singleton
// it handles all sounds and music in the game
public partial class AudioManager : Node
{
    // the singleton instance so other scripts can call it
    public static AudioManager Instance { get; private set; }

    // drag sound files into these slots in the inspector
    [Export] public AudioStream CardSnapSound { get; set; }
    [Export] public AudioStream RiftThudSound { get; set; }
    [Export] public AudioStream ScoreTickSound { get; set; }
    [Export] public AudioStream SeveranceSound { get; set; }
    [Export] public AudioStream NormalMusic { get; set; }
    [Export] public AudioStream BossMusic { get; set; }
    [Export] public AudioStream GameOverSound { get; set; }

    // the audio players
    private AudioStreamPlayer sfxPlayer;
    private AudioStreamPlayer scoreTickPlayer;
    private AudioStreamPlayer bgmPlayer;
    private AudioStreamPlayer gameOverPlayer;

    public override void _Ready()
    {
        // set up singleton
        Instance = this;

        // make sure this node stays between scenes
        ProcessMode = Node.ProcessModeEnum.Always;

        // create the sfx player
        sfxPlayer = new AudioStreamPlayer();
        sfxPlayer.VolumeDb = 0f;
        AddChild(sfxPlayer);

        // create a separate player for score ticks so we can change pitch
        scoreTickPlayer = new AudioStreamPlayer();
        scoreTickPlayer.VolumeDb = -5f;
        AddChild(scoreTickPlayer);

        // create the background music player
        bgmPlayer = new AudioStreamPlayer();
        bgmPlayer.VolumeDb = -5f;
        AddChild(bgmPlayer);

        // create the game over player so it doesnt interrupt music mid fade
        gameOverPlayer = new AudioStreamPlayer();
        gameOverPlayer.VolumeDb = 0f;
        AddChild(gameOverPlayer);

        // make bgm loop when it ends
        bgmPlayer.Finished += OnBgmFinished;
    }

    // called when the music ends, loops it
    private void OnBgmFinished()
    {
        bgmPlayer.Play();
    }

    // play the card snap sound
    public void PlayCardSnap()
    {
        if (CardSnapSound != null)
        {
            sfxPlayer.Stream = CardSnapSound;
            // random pitch so cards dont all sound the same
            float randomPitch = (float)GD.RandRange(0.9, 1.1);
            sfxPlayer.PitchScale = randomPitch;
            sfxPlayer.Play();
        }
    }

    // play the rift thud sound
    public void PlayRiftThud()
    {
        if (RiftThudSound != null)
        {
            sfxPlayer.Stream = RiftThudSound;
            sfxPlayer.PitchScale = 0.8f;
            sfxPlayer.Play();
        }
    }

    // play the score tick sound with a pitch multiplier
    public void PlayScoreTick(float pitchMultiplier)
    {
        if (ScoreTickSound != null)
        {
            scoreTickPlayer.Stream = ScoreTickSound;
            scoreTickPlayer.PitchScale = pitchMultiplier;
            scoreTickPlayer.Play();
        }
    }

    // play the severance sound
    public void PlaySeverance()
    {
        if (SeveranceSound != null)
        {
            sfxPlayer.Stream = SeveranceSound;
            sfxPlayer.PitchScale = 0.6f; // deep and ominous
            sfxPlayer.Play();
        }
    }

    // play the game over sound and fade out the music
    public async void PlayGameOver()
    {
        // fade out the bgm
        if (bgmPlayer.Playing)
        {
            Tween fadeOutTween = CreateTween();
            fadeOutTween.TweenProperty(bgmPlayer, "volume_db", -40f, 1.0f).SetTrans(Tween.TransitionType.Sine);
            await ToSignal(fadeOutTween, Tween.SignalName.Finished);
        }

        // play the game over sound
        if (GameOverSound != null)
        {
            gameOverPlayer.Stream = GameOverSound;
            gameOverPlayer.PitchScale = 1.0f;
            gameOverPlayer.Play();
        }

        // wait 2 seconds then bring the music back
        await ToSignal(GetTree().CreateTimer(2.0f), SceneTreeTimer.SignalName.Timeout);

        Tween fadeInTween = CreateTween();
        fadeInTween.TweenProperty(bgmPlayer, "volume_db", -5f, 1.5f).SetTrans(Tween.TransitionType.Sine);
    }

    // start playing the normal background music
    public void PlayNormalMusic()
    {
        if (NormalMusic != null && bgmPlayer.Stream != NormalMusic)
        {
            bgmPlayer.Stream = NormalMusic;
            bgmPlayer.VolumeDb = -5f;
            bgmPlayer.Play();
        }
    }

    // start playing the boss music
    public void PlayBossMusic()
    {
        if (BossMusic != null && bgmPlayer.Stream != BossMusic)
        {
            bgmPlayer.Stream = BossMusic;
            bgmPlayer.VolumeDb = -5f;
            bgmPlayer.Play();
        }
    }
}
