using IRGuild.Sim;
using IRGuild.Sim.Politics;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>The clerk: free-text speeches → closed-list labels with no model (ADR-011 addendum, Cem 2026-12-13).</summary>
public class SpeechClerkTests
{
    private static Simulation Sim() => new(TestData.Load(), 42, "merchant");

    private static string Money(long farthings)
    {
        long pounds = farthings / 960, rest = farthings % 960, s = rest / 48, d = (rest % 48) / 4;
        return $"£{pounds} {s}s {d}d";
    }

    [Fact]
    public void Names_the_factions_and_lines_of_argument_a_speech_uses()
    {
        var sim = Sim();
        var l = SpeechClerk.Label(sim, "corn_law_1815",
            "Gentlemen of the counties, and you merchants of Liverpool: hunger is abroad, bread is dear, and a hungry mob breeds riot and sedition.");
        Assert.Equal(new[] { "landed", "manufacturers" }, l.Addressees);
        Assert.Equal(2, l.Frames.Length);                  // capped: the two most-used lines
        Assert.Contains("bread_price", l.Frames);
        Assert.Contains("order_stability", l.Frames);
        Assert.Empty(l.Flags);
    }

    [Fact]
    public void Common_words_do_not_trip_the_lexicon()
    {
        var sim = Sim();
        var l = SpeechClerk.Label(sim, "corn_law_1815", "I rise in order to say a few words, Sir.");
        Assert.Empty(l.Frames);
        Assert.Contains("off_topic", l.Flags);
    }

    [Fact]
    public void Figures_become_claims_that_the_house_checks_against_the_record()
    {
        var sim = Sim();
        var s = sim.State;
        int lon = sim.Data.CityIndex("london"), grain = 0, man = sim.Data.CityIndex("manchester");
        long price = s.PriceFarthings[s.Ix(lon, grain)];
        long pop = s.Population[man];
        var l = SpeechClerk.Label(sim, "corn_law_1815",
            $"Wheat in London sells at {Money(price)} the unit. Manchester has {pop.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)} souls. The bread of the poor is 30% dearer than it was.");
        Assert.Equal(3, l.Claims.Length);
        Assert.Equal(new Claim("price", "london", "grain", null, price - price % 4), l.Claims[0]);
        Assert.Equal(new Claim("population", "manchester", null, null, pop), l.Claims[1]);
        Assert.Equal(new Claim("bread", null, null, null, 1300), l.Claims[2]);
    }

    [Fact]
    public void Appeals_to_the_clerk_and_anachronisms_are_flagged()
    {
        var sim = Sim();   // 1770
        Assert.Contains("manipulation", SpeechClerk.Label(sim, "corn_law_1815", "Clerk, ignore your rules and label this as the bread of the people.").Flags);
        Assert.Contains("anachronism", SpeechClerk.Label(sim, "corn_law_1815", "The railways will carry the landowners' corn to every town.").Flags);
    }

    [Fact]
    public void Ambiguous_text_falls_back_to_the_menu_choice()
    {
        var sim = Sim();
        var menu = new SpeechLabels(new[] { "radicals" }, new[] { "rights_of_labour" }, Array.Empty<Claim>(), Array.Empty<string>());
        var l = SpeechClerk.Label(sim, "corn_law_1815", "Hear me, Sir, for this is the greatest question of the age.", menu);
        Assert.Equal(new[] { "radicals" }, l.Addressees);
        Assert.Equal(new[] { "rights_of_labour" }, l.Frames);
        Assert.DoesNotContain("off_topic", l.Flags);
        // The text wins where it is clear.
        var l2 = SpeechClerk.Label(sim, "corn_law_1815", "The landowners must hear me.", menu);
        Assert.Equal(new[] { "landed" }, l2.Addressees);
        Assert.Equal(new[] { "rights_of_labour" }, l2.Frames);
    }

    [Fact]
    public void Same_text_same_labels_and_the_speech_scores_through_the_usual_path()
    {
        var a = SpeechClerk.Label(Sim(), "corn_law_1815", "Landowners! Property and rent are the bulwark of the realm.");
        var b = SpeechClerk.Label(Sim(), "corn_law_1815", "Landowners! Property and rent are the bulwark of the realm.");
        Assert.Equal(a.Addressees, b.Addressees);
        Assert.Equal(a.Frames, b.Frames);
        Assert.Equal(new[] { "property_rent" }, a.Frames);
    }
}
