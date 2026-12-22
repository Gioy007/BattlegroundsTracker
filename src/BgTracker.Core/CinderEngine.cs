using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace BgTracker;

/// <summary>
/// cinder-hs's combat simulator (ADR 0003), through the native bridge in native/combat-odds.
/// Its catalog is built in memory from the bytes of a HearthstoneJSON cards.json.
/// Every failure in the bridge, panics included, comes back as an <see cref="InvalidOperationException"/>.
/// </summary>
public sealed class CinderEngine : ICombatOddsEngine, IDisposable
{
    IntPtr engine;

    public CinderEngine(byte[] cardsJson) => Check(Native.EngineNew(cardsJson, (nuint)cardsJson.Length, out engine));

    /// <summary>An engine with a build's cached card data, the file <see cref="Cards.Load"/> reads.</summary>
    public static CinderEngine FromCache(int build) => new(File.ReadAllBytes(Cards.CachePath(build, Cards.CacheDir)));

    /// <summary>How many Battlegrounds cards cinder's catalog holds.</summary>
    public int BattlegroundsCardCount
    {
        get { Check(Native.CardCount(engine, out var count)); return count; }
    }

    public bool Feed(string line)
    {
        var bytes = Encoding.UTF8.GetBytes(line);
        Check(Native.Feed(engine, bytes, (nuint)bytes.Length, out var newSnapshot));
        return newSnapshot;
    }

    public CombatEstimate Estimate()
    {
        Check(Native.Estimate(engine, out var json));
        return JsonSerializer.Deserialize<CombatEstimate>(TakeString(json), JsonSerializerOptions.Web)!;
    }

    /// <summary>
    /// How the latest Combat really ended; null while it isn't over, or when the log doesn't tell. The log tells it before the client
    /// shows it, so it is only for <see cref="OddsCheck"/>: it is not in <see cref="ICombatOddsEngine"/>, to keep it from the Game and the overlay.
    /// </summary>
    public CombatResult? ObservedResult()
    {
        Check(Native.ObservedResult(engine, out var json));
        return JsonSerializer.Deserialize<CombatResult>(TakeString(json), JsonSerializerOptions.Web);
    }

    // The tracker drops an engine while an estimate may still be using it, so the garbage collector frees it: see Check.
    ~CinderEngine() => Native.EngineFree(engine);

    /// <summary>Frees the engine now. No call may be under way on another thread.</summary>
    // After Dispose the handle is null, which the bridge reports as an error rather than touching freed memory.
    public void Dispose()
    {
        Native.EngineFree(engine);
        engine = IntPtr.Zero;
        GC.SuppressFinalize(this);
    }

    void Check(IntPtr error)
    {
        GC.KeepAlive(this); // the native call is over: until here the engine must not be finalized
        if (error != IntPtr.Zero) throw new InvalidOperationException($"Combat odds bridge: {TakeString(error)}");
    }

    static string TakeString(IntPtr text)
    {
        var copy = Marshal.PtrToStringUTF8(text)!;
        Native.StringFree(text);
        return copy;
    }

    static class Native
    {
        const string Library = "combat_odds";

        [DllImport(Library, EntryPoint = "combat_odds_engine_new")]
        public static extern IntPtr EngineNew(byte[] cardsJson, nuint length, out IntPtr engine);

        [DllImport(Library, EntryPoint = "combat_odds_card_count")]
        public static extern IntPtr CardCount(IntPtr engine, out int count);

        [DllImport(Library, EntryPoint = "combat_odds_feed")]
        public static extern IntPtr Feed(IntPtr engine, byte[] line, nuint length, [MarshalAs(UnmanagedType.U1)] out bool newSnapshot);

        [DllImport(Library, EntryPoint = "combat_odds_estimate")]
        public static extern IntPtr Estimate(IntPtr engine, out IntPtr json);

        [DllImport(Library, EntryPoint = "combat_odds_observed_result")]
        public static extern IntPtr ObservedResult(IntPtr engine, out IntPtr json);

        [DllImport(Library, EntryPoint = "combat_odds_engine_free")]
        public static extern void EngineFree(IntPtr engine);

        [DllImport(Library, EntryPoint = "combat_odds_string_free")]
        public static extern void StringFree(IntPtr text);
    }
}
