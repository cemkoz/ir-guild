using System.Buffers.Binary;
using System.Security.Cryptography;
using IRGuild.Sim.World;

namespace IRGuild.Sim.Hashing;

/// <summary>
/// SHA-256 over a canonical little-endian encoding of the full WorldState. Two runs are
/// considered identical iff their hashes match. Any field added to WorldState must be added here.
/// </summary>
public static class StateHasher
{
    public static string Hash(WorldState s)
    {
        using var ms = new MemoryStream();
        var buf = new byte[8];
        void W(long v) { BinaryPrimitives.WriteInt64LittleEndian(buf, v); ms.Write(buf, 0, 8); }
        void U(ulong v) { BinaryPrimitives.WriteUInt64LittleEndian(buf, v); ms.Write(buf, 0, 8); }

        U(s.Seed);
        W(s.Tick);
        W(s.CityCount);
        W(s.GoodCount);
        foreach (var p in s.Population) W(p);
        foreach (var x in s.Stock) W(x);
        foreach (var x in s.PriceFarthings) W(x);
        foreach (var x in s.SupplyShock) W(x.Raw);
        W(s.InTransit.Count);
        foreach (var sh in s.InTransit) { W(sh.ArrivalTick); W(sh.ToCity); W(sh.Good); W(sh.Quantity); }
        W(s.PriceClampHits);
        W(s.UnmetDemandUnits);
        U(s.ShockRng.State);
        U(s.ShockRng.Increment);

        return Convert.ToHexString(SHA256.HashData(ms.ToArray())).ToLowerInvariant();
    }
}
