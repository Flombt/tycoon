using System;
using UnityEngine;

namespace Tycoon.Commerce
{
    // Providers marshal callbacks to Unity's main thread. A declined or unavailable ad never pays.
    public interface IStoreServices : IDisposable
    {
        int Revision { get; }
        bool CanWatch { get; }
        bool PrivacyRequired { get; }
        string Price(string id);
        void Privacy();
        void ShowReward(string placement, Action<bool> completed);
        void Purchase(string product, Action<string> status);
        void Poll();
    }

    public static class StoreServices
    {
        // Only a verified pending order can reach the ledger. Return true after a durable save.
        public static Func<Func<string,string,bool>, IStoreServices> Connect;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Connect = null;
    }

    public sealed class ThemeEvent
    {
        public readonly string Name, Caption, Icon, Coach;
        public ThemeEvent(string name, string caption, string icon, string coach = "Car spécial")
        {
            Name = name;
            Caption = caption;
            Icon = icon;
            Coach = coach;
        }
    }
}
