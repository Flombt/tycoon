using System;
using System.IO;
using UnityEngine;

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        void SeedTelephoneCareer(string location)
        {
            if (Directory.Exists(location) && Directory.GetFiles(location, "*.sav*").Length > 0) return;

            var seed = Resources.Load<TextAsset>("SnowliftTelephoneCareer");
            if (seed == null) throw new InvalidOperationException("La carrière du test des rappels est absente.");

            var record = ValleyFormat.Decode(seed.bytes, false, out _);
            long now = clock.Seconds;
            long supplement = Math.Max(0L, 4_500_000L - record.state.coinsCents);
            record.state.coinsCents += supplement;
            record.state.earnedCents += supplement;
            record.state.lastUtc = now;
            var game = StationSimulation.Restore(record.state);
            game.ArrivalsEnabled = true;
            using var seedArchive = new ValleyArchive(location);
            seedArchive.Save(game, record.options, now);
        }
    }
}
