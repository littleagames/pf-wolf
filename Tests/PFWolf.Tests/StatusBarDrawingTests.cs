namespace PFWolf.Tests;

public class StatusBarDrawingTests
{
    // With no assets there's no layout, so nothing is drawn and no manager is needed
    private static StatusBarDrawing Bar(GameSession session, bool fullScreen = false) =>
        new(null!, null, null!, null!, null!, null!, null!, null!, session,
            new Configuration.GameSettings { ViewSize = fullScreen ? 21 : 19 }, new StatusBarHooks(map => map, (text, _, _) => [text]));

    [Test]
    public void Shows_For_The_Local_Player_With_A_View_That_Leaves_Room()
    {
        Assert.That(Bar(new GameSession()).StatusBarHidden, Is.False);
    }

    [Test]
    public void Hidden_With_The_View_Full_Screen()
    {
        Assert.That(Bar(new GameSession { InGame = true }, fullScreen: true).StatusBarHidden, Is.True);
    }

    [Test]
    public void Hidden_While_Another_Player_Acts()
    {
        // Arrange: the bar is this machine's player's
        var session = new GameSession();
        session.Players.Add(new Entities.PlayerState());
        var bar = Bar(session);

        // Act / Assert
        using (session.ActAs(session.Players[1]))
            Assert.That(bar.StatusBarHidden, Is.True);
        Assert.That(bar.StatusBarHidden, Is.False);
    }

    [Test]
    public void Without_A_Layout_It_Is_Empty_And_Draws_Nothing()
    {
        // Arrange
        var session = new GameSession();
        session.PlayerState.Health = 50;
        var bar = Bar(session);

        // Act / Assert: the managers it's given are null, so drawing anything would throw
        Assert.That(bar.StatusBar, Is.SameAs(StatusBarDrawing.NoStatusBar));
        Assert.DoesNotThrow(() =>
        {
            bar.DrawFace();
            bar.DrawHealth();
            bar.DrawArmor();
            bar.DrawKeys();
            bar.DrawLives();
            bar.DrawScore();
            bar.DrawWeaponPic();
            bar.DrawTopBar();
            bar.DrawLocation();
            bar.DrawRadarGauge();
            bar.DrawLevelTimer();
            bar.DrawInfoArea(force: true);
            bar.UpdateHeartMonitor();
            bar.DrawHeartMonitor(force: true);
        });
        Assert.That(bar.HasInfoArea, Is.False);
    }

    [TestCase(0, 0)]
    [TestCase(15, 0)]
    [TestCase(16, 1)]
    [TestCase(48, 3)]       // the last picture
    [TestCase(64, 2)]       // then back down
    [TestCase(80, 1)]
    [TestCase(96, 0)]       // and round again
    public void A_Use_Hints_Pictures_Go_Back_And_Forth(int time, int frame)
    {
        Assert.That(StatusBarDrawing.HintFrame(time, 16, 4), Is.EqualTo(frame));
    }

    [Test]
    public void A_Single_Picture_Hint_Doesnt_Animate()
    {
        Assert.That(StatusBarDrawing.HintFrame(1234, 16, 1), Is.Zero);
    }

    [TestCase(42, 6, true, "    42", -1)]
    [TestCase(-1, 6, true, "    -1", -1)]
    [TestCase(-1, 6, false, "     1", 4)]        // a blank where the minus sign is drawn
    [TestCase(1234567, 6, true, "234567", -1)]   // too long: the last digits
    [TestCase(-1234567, 6, false, " 34567", 0)]  // too long and below 0: the sign kept
    [TestCase(-5, 0, false, " 5", 0)]            // as long as it is
    public void A_Number_Keeps_Its_Minus_Sign(int number, int digits, bool fontHasMinus, string text, int minusAt)
    {
        var element = new Assets.StatusBarElement { Digits = digits };
        Assert.That(StatusBarDrawing.NumberText(element, number, fontHasMinus), Is.EqualTo((text, minusAt)));
    }

    [Test]
    public void A_Numbers_Minus_Sign_Comes_After_Its_Prefix()
    {
        var element = new Assets.StatusBarElement { Digits = 0, Prefix = "FRAGS-", Suffix = "!" };
        Assert.That(StatusBarDrawing.NumberText(element, -3, fontHasMinus: false), Is.EqualTo(("FRAGS- 3!", 6)));
    }

    [TestCase(0, 8, 1, 8)]              // under 1500 left: 8 a tic
    [TestCase(0, 1500, 1, 8)]           // 1500 exactly is still the slow way
    [TestCase(0, 1501, 1, 375)]         // over it: a quarter of what's left
    [TestCase(0, 100000, 1, 25000)]
    [TestCase(0, 100000, 2, 43750)]     // and a quarter of what's left after that
    [TestCase(0, 5, 1, 5)]              // never past the score
    [TestCase(1000, 1012, 3, 1012)]
    [TestCase(1000, 1100, 3, 1024)]     // 8 for each tic
    [TestCase(5000, 200, 1, 200)]       // a score that went down is shown at once
    [TestCase(5000, 200, 0, 200)]       // even with no tics gone by
    [TestCase(300, 300, 1, 300)]
    public void The_Shown_Score_Climbs_As_Bstone_Counts_It(int shown, int score, int tics, int after)
    {
        Assert.That(StatusBarDrawing.CountUpScore(shown, score, tics), Is.EqualTo(after));
    }

    [Test]
    public void From_0_To_100000_The_Climb_Takes_A_Few_Seconds()
    {
        // Act: tics until it's there
        int shown = 0, tics = 0;
        while (shown < 100000)
        {
            shown = StatusBarDrawing.CountUpScore(shown, 100000, 1);
            tics++;
        }

        // Assert: quickly to within 1500, then 8 a tic (bstone: under 3 seconds at 70 tics a second)
        Assert.That(tics, Is.InRange(150, 210));
    }

    // A layout with a score part (no font, so nothing's drawn and no manager is needed)
    private static (StatusBarDrawing Bar, GameSession Session) ScoreBar(bool countUp)
    {
        var session = new GameSession();
        var bar = Bar(session);
        bar.StatusBar = new Assets.StatusBarAsset(new() { ["score"] = new Assets.StatusBarElement { Digits = 7, CountUp = countUp } });
        return (bar, session);
    }

    [Test]
    public void With_Count_Up_Points_Scored_Are_Counted_Up_To()
    {
        // Arrange: the counting has started from 0
        var (bar, session) = ScoreBar(countUp: true);
        bar.TickScore(1);

        // Act
        session.PlayerState.Score = 1000;
        int atOnce = bar.ShownScore;
        bar.TickScore(1);
        int afterATic = bar.ShownScore;
        bar.TickScore(200);

        // Assert
        Assert.That((atOnce, afterATic, bar.ShownScore), Is.EqualTo((0, 8, 1000)));
    }

    [Test]
    public void Without_Count_Up_The_Score_Is_Shown_At_Once()
    {
        // Arrange
        var (bar, session) = ScoreBar(countUp: false);
        bar.TickScore(1);

        // Act
        session.PlayerState.Score = 1000;

        // Assert
        Assert.That(bar.ShownScore, Is.EqualTo(1000));
    }

    [Test]
    public void A_Score_Gone_Down_Is_Shown_At_Once()
    {
        // Arrange: 5000 counted up to
        var (bar, session) = ScoreBar(countUp: true);
        bar.TickScore(1);
        session.PlayerState.Score = 5000;
        bar.TickScore(1000);

        // Act: a new game, or a death putting the floor's score back
        session.PlayerState.Score = 0;

        // Assert
        Assert.That(bar.ShownScore, Is.Zero);
        bar.TickScore(1);
        Assert.That(bar.ShownScore, Is.Zero);
    }

    [Test]
    public void A_Loaded_Games_Score_Is_Shown_At_Once()
    {
        // Arrange: counting from 0
        var (bar, session) = ScoreBar(countUp: true);
        bar.TickScore(1);

        // Act: a game with a higher score loaded
        session.PlayerState.Score = 250000;
        bar.ShowScoreAtOnce();
        int loaded = bar.ShownScore;
        bar.TickScore(1);

        // Assert
        Assert.That((loaded, bar.ShownScore), Is.EqualTo((250000, 250000)));
    }

    [Test]
    public void The_Score_Isnt_Counted_While_Another_Player_Acts()
    {
        // Arrange: a second player, the bar the local one's
        var (bar, session) = ScoreBar(countUp: true);
        session.Players.Add(new Entities.PlayerState());
        bar.TickScore(1);
        session.LocalPlayer.Score = 800;

        // Act
        using (session.ActAs(session.Players[1]))
            bar.TickScore(1);

        // Assert: still where it was for the local player
        Assert.That(bar.ShownScore, Is.Zero);
    }

    private static readonly Assets.StatusBarElement MessageLight = new() { Lit = "LIT", Dim = "DIM" };

    [TestCase(true, false, "LIT")]      // a message up (bstone's BRI_LIGHTPIC)
    [TestCase(false, false, "DIM")]     // the idle text back (DisplayNoMoMsgs' DIM_LIGHTPIC)
    [TestCase(false, true, null)]       // the ready text: the bar's own picture
    [TestCase(true, true, "LIT")]       // a message ends the ready text
    public void The_Message_Light_Is_Lit_While_A_Message_Is_Up(bool messageShown, bool readyText, string? pic)
    {
        Assert.That(StatusBarDrawing.MessageLightPic(MessageLight, messageShown, readyText), Is.EqualTo(pic));
    }

    [Test]
    public void Doesnt_Grin_Without_A_Pickup_Sound()
    {
        Assert.That(Bar(new GameSession()).Grinning, Is.False);
    }

    // Player has no face of its own; Guard does, Elite inherits it, Dog gives only a face
    private const string ClassesYaml = """
        Player:
          properties:
            "player.maxhealth": 100
        GuardPlayer:
          parent: Player
          properties:
            "player.face": [GUARDLEFT, GUARDAHEAD, GUARDRIGHT]
            "player.facedead": GUARDDEAD
            "player.faceouch": GUARDPAIN
        ElitePlayer:
          parent: GuardPlayer
        DogPlayer:
          parent: Player
          properties:
            "player.face": DOGHEAD
        """;

    private static (StatusBarDrawing Bar, Entities.PlayerState Player) FaceBar(string playerClass, int health = 100, GameSession? session = null)
    {
        session ??= new GameSession();
        var bar = new StatusBarDrawing(null!, null, null!, null!, new InventoryManager(ActorDefs.Metadata(ClassesYaml)), null!, null!, null!,
            session, new Configuration.GameSettings(), new StatusBarHooks(map => map, (text, _, _) => [text]));
        var face = new Assets.StatusBarElement
        {
            Faces = [new() { Health = 50, Pics = ["FACE1A", "FACE1B", "FACE1C"] }, new() { Health = 1, Pics = ["FACE2A"] }],
            Dead = "FACE8A",
            Ouch = "OUCH",
            God = ["GOD0", "GOD1", "GOD2"],
            Waiting = ["WAIT0", "WAIT1"],
        };
        bar.StatusBar = new Assets.StatusBarAsset(new() { ["face"] = face });
        session.PlayerState.PlayerClass = playerClass;
        session.PlayerState.Health = (short)health;
        return (bar, session.PlayerState);
    }

    [TestCase(100, 0, "GOD0")]
    [TestCase(5, 2, "GOD2")]        // the same at any health
    [TestCase(0, 1, "FACE8A")]      // killed outright
    public void God_Mode_Has_Its_Own_Faces(int health, int frame, string pic)
    {
        // Arrange
        var session = new GameSession { GodMode = 1 };
        var (bar, player) = FaceBar("Player", health, session);
        player.FaceFrame = (short)frame;

        // Act / Assert
        Assert.That(bar.FacePic(), Is.EqualTo(pic));
    }

    [Test]
    public void A_Class_Face_Stays_In_God_Mode_And_Doesnt_Get_Bored()
    {
        var (bar, _) = FaceBar("GuardPlayer", session: new GameSession { GodMode = 1 });
        Assert.That(bar.FacePic(), Is.EqualTo("GUARDLEFT"));
        Assert.That(bar.WaitingPics(), Is.Empty);
        Assert.That(FaceBar("Player").Bar.WaitingPics(), Is.EqualTo(new[] { "WAIT0", "WAIT1" }));
    }

    [Test]
    public void A_Class_Without_A_Face_Shows_The_Layouts_By_Health()
    {
        // Arrange
        var (bar, player) = FaceBar("Player", health: 20);
        player.FaceFrame = 2;

        // Act / Assert
        Assert.That(bar.FacePic(), Is.EqualTo("FACE2A"));
        player.Health = 0;
        Assert.That(bar.FacePic(), Is.EqualTo("FACE8A"));
        Assert.That(bar.OuchPic(), Is.EqualTo("OUCH"));
    }

    [TestCase(100, 0, "GUARDLEFT")]
    [TestCase(100, 2, "GUARDRIGHT")]
    [TestCase(5, 1, "GUARDAHEAD")]       // the same at any health
    [TestCase(0, 1, "GUARDDEAD")]
    public void A_Class_Face_Looks_Around_At_Every_Health(int health, int frame, string pic)
    {
        // Arrange
        var (bar, player) = FaceBar("GuardPlayer", health);
        player.FaceFrame = (short)frame;

        // Act / Assert
        Assert.That(bar.FacePic(), Is.EqualTo(pic));
    }

    [Test]
    public void A_Class_Face_Is_Inherited()
    {
        // Act / Assert
        Assert.That(FaceBar("ElitePlayer").Bar.FacePic(), Is.EqualTo("GUARDLEFT"));
    }

    [Test]
    public void A_Class_Face_Without_Its_Own_Dead_Or_Ouch_Keeps_Its_Face()
    {
        // Arrange
        var (bar, _) = FaceBar("DogPlayer", health: 0);

        // Act / Assert: not BJ's dead face or wince
        Assert.That(bar.FacePic(), Is.EqualTo("DOGHEAD"));
        Assert.That(bar.OuchPic(), Is.Null);
        Assert.That(FaceBar("GuardPlayer").Bar.OuchPic(), Is.EqualTo("GUARDPAIN"));
    }

    [Test]
    public void The_Part_In_The_Mode_Has_Its_Face_First()
    {
        // Arrange: a Guard playing the part of a dog
        var (bar, player) = FaceBar("GuardPlayer");
        player.RoleClass = "DogPlayer";

        // Act / Assert
        Assert.That(bar.FacePic(), Is.EqualTo("DOGHEAD"));
    }
}
