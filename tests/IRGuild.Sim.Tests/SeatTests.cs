using IRGuild.Sim;
using IRGuild.Sim.Commands;
using IRGuild.Sim.Dynasty;
using Xunit;

namespace IRGuild.Sim.Tests;

/// <summary>Country seats (ADR-013 addendum "Country seats").</summary>
public class SeatTests
{
    private const string P = Simulation.PlayerFirmId;

    [Fact]
    public void A_merchant_family_gets_a_seat_near_its_home_town_when_it_first_buys_land()
    {
        var data = TestData.Load();
        var sim = new Simulation(data, 42, "merchant");
        var fam = sim.Snapshot().Families!.First(f => f.Firm == P);
        Assert.Null(fam.Seat);
        sim.Execute(new BuyLandCommand(0, P, 96_000));
        var seat = sim.Snapshot().Families!.First(f => f.Firm == P).Seat;
        Assert.NotNull(seat);
        string home = data.Cities[sim.State.Firms[0].HomeCity].Id;
        var county = data.Dynasty!.File.Seats.Counties.First(c => c.Id == seat!.CountyId);
        Assert.Contains(home, county.Near);
        int j = data.Dynasty.File.Seats.Jitter;
        Assert.InRange(seat!.MapX, county.X - j, county.X + j);
        Assert.InRange(seat.MapY, county.Y - j, county.Y + j);
        Assert.Matches(@"^\w+ (Park|Hall|Grange|Court|House|Manor|Abbey|Place)$", seat.Name);
        // Selling the land keeps the seat (the family's place in the county does not move).
        sim.Execute(new SellLandCommand(sim.Tick, P, 96_000));
        Assert.Equal(seat, sim.Snapshot().Families!.First(f => f.Firm == P).Seat);
    }

    [Fact]
    public void Landed_families_start_with_seats_and_seats_are_deterministic()
    {
        var a = new Simulation(TestData.Load(), 7, "gentry");
        var b = new Simulation(TestData.Load(), 7, "gentry");
        var fa = a.Snapshot().Families!;
        Assert.All(fa.Where(f => f.LandFarthings > 0 || f.House != "none"), f => Assert.NotNull(f.Seat));
        Assert.All(fa.Where(f => f.LandFarthings == 0 && f.House == "none"), f => Assert.Null(f.Seat));
        Assert.Equal(fa.Select(f => f.Seat), b.Snapshot().Families!.Select(f => f.Seat));
        Assert.True(fa.Where(f => f.Seat != null).Select(f => f.Seat!.CountyId).Distinct().Count() > 5, "background seats spread over counties");
    }

    [Fact]
    public void Seats_persist_through_long_runs_for_every_landed_family()
    {
        var sim = new Simulation(TestData.Load(), 42, "merchant");
        sim.RunTicks(40 * Simulation.TicksPerYear);
        Assert.All(sim.Snapshot().Families!.Where(f => !f.Extinct && (f.LandFarthings > 0 || f.House != "none")), f => Assert.NotNull(f.Seat));
    }
}
