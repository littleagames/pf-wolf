using PFWolf.Ui;

namespace PFWolf.Tests;

/// <summary>
/// ^BE in presenter text rings the bell and waits until it's done (bstone's
/// sd_wait_sound_done), but never longer than BellWaitLimit
/// </summary>
public class PresenterBellTests
{
    [Test]
    public void It_Waits_Until_The_Sound_Stops()
    {
        int ticks = 0;
        uint time = 0;

        TextPresenter.WaitWhile(() => ticks < 5, () => { ticks++; time++; }, () => time, TextPresenter.BellWaitLimit);

        Assert.That(ticks, Is.EqualTo(5));
    }

    [Test]
    public void A_Sound_That_Never_Stops_Is_Waited_For_Only_Up_To_The_Limit()
    {
        uint time = 0;

        TextPresenter.WaitWhile(() => true, () => time++, () => time, TextPresenter.BellWaitLimit);

        Assert.That(time, Is.EqualTo(TextPresenter.BellWaitLimit));
    }

    [Test]
    public void No_Sound_No_Wait()
    {
        int ticks = 0;

        TextPresenter.WaitWhile(() => false, () => ticks++, () => 0, TextPresenter.BellWaitLimit);

        Assert.That(ticks, Is.Zero);
    }
}
