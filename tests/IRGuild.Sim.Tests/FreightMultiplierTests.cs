using System.Text.Json.Nodes;
using IRGuild.Sim.Data;
using Xunit;

namespace IRGuild.Sim.Tests;

public class FreightMultiplierTests
{
    [Fact]
    public void Era_freightMultiplier_scales_both_freight_classes()
    {
        var tmp = Directory.CreateTempSubdirectory("irguild-fm").FullName;
        foreach (var f in Directory.GetFiles(TestData.GameDataDir)) File.Copy(f, Path.Combine(tmp, Path.GetFileName(f)));
        var links = JsonNode.Parse(File.ReadAllText(Path.Combine(tmp, "links.json")))!.AsArray();
        links[0]!["eras"]![0]!["freightMultiplier"] = 2.0;
        File.WriteAllText(Path.Combine(tmp, "links.json"), links.ToJsonString());
        var baseData = TestData.Load();
        var war = GameData.LoadFromDirectory(tmp);
        string from = links[0]!["from"]!.GetValue<string>(), to = links[0]!["to"]!.GetValue<string>();
        LinkEra Era(GameData d) => d.Links.Single(l =>
            (d.Cities[l.CityA].Id == from && d.Cities[l.CityB].Id == to) || (d.Cities[l.CityA].Id == to && d.Cities[l.CityB].Id == from)).Eras[0];
        Assert.Equal(2 * Era(baseData).BulkFarthingsPerTonne, Era(war).BulkFarthingsPerTonne);
        Assert.Equal(2 * Era(baseData).MerchandiseFarthingsPerTonne, Era(war).MerchandiseFarthingsPerTonne);
        Directory.Delete(tmp, true);
    }
}
