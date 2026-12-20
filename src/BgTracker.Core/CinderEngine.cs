using System.Runtime.InteropServices;

namespace BgTracker;

/// <summary>
/// cinder-hs's combat simulator (ADR 0003), through the native bridge in native/combat-odds.
/// Its catalog is built in memory from the bytes of a HearthstoneJSON cards.json.
/// Every failure in the bridge, panics included, comes back as an <see cref="InvalidOperationException"/>.
/// </summary>
public sealed class CinderEngine : IDisposable
{
    IntPtr engine;

    public CinderEngine(byte[] cardsJson) => Check(Native.EngineNew(cardsJson, (nuint)cardsJson.Length, out engine));

    /// <summary>How many Battlegrounds cards cinder's catalog holds.</summary>
    public int BattlegroundsCardCount
    {
        get { Check(Native.CardCount(engine, out var count)); return count; }
    }

    // After Dispose the handle is null, which the bridge reports as an error rather than touching freed memory.
    public void Dispose()
    {
        Native.EngineFree(engine);
        engine = IntPtr.Zero;
    }

    static void Check(IntPtr error)
    {
        if (error == IntPtr.Zero) return;
        var message = Marshal.PtrToStringUTF8(error);
        Native.ErrorFree(error);
        throw new InvalidOperationException($"Combat odds bridge: {message}");
    }

    static class Native
    {
        const string Library = "combat_odds";

        [DllImport(Library, EntryPoint = "combat_odds_engine_new")]
        public static extern IntPtr EngineNew(byte[] cardsJson, nuint length, out IntPtr engine);

        [DllImport(Library, EntryPoint = "combat_odds_card_count")]
        public static extern IntPtr CardCount(IntPtr engine, out int count);

        [DllImport(Library, EntryPoint = "combat_odds_engine_free")]
        public static extern void EngineFree(IntPtr engine);

        [DllImport(Library, EntryPoint = "combat_odds_error_free")]
        public static extern void ErrorFree(IntPtr error);
    }
}
