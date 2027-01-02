// L'état enregistré d'une partie : mêmes champs et même ordre que le JSON du jeu web.
using System;
using System.Collections.Generic;

namespace Trone
{
    public enum Phase { Belt, Line, Load, Seated, Work, Done, Unload, Out, Stock, Carry }
    public enum VanPhase { Road, Wait, Enter, Back, Dock, Ready, Leave }

    public sealed class Item
    {
        public int id, look, mask, value, missed, seen, phase, at, slot, from;
        public double along, side;
        public int epoch, ticket, frown, carrier, since, until;
        public Phase Phase { get => (Phase)phase; set => phase = (int)value; }
    }
    public sealed class Van
    {
        public int id, kind, bay, look, load, got, coming;
        public double paid;
        public int phase;
        public double along;
        public int since;
        public bool clear;
        [Ajoute] public int stay = -1;
        public VanPhase Phase { get => (VanPhase)phase; set => phase = (int)value; }
    }
    public sealed class Carrier { public int item, van, since, dropAt, until; public double x, z, to; }
    public sealed class FacilityState
    {
        public string id;
        public int level, speed, fare, served, finishAt, boardAt, runUntil, outAt;
        public bool draining;
        public double[] sales, miss;
    }
    public sealed class WalletState
    {
        public int gems, activeToday, queue, day, dailyClaim, primeAt, groupAt;
        public double baseCash, absenceSeconds;
        public int ticket, clock;
        public double offerCash;
        public int shownAt;
        public double typicalMinute;
        public string offer;
        public bool quiet;
    }
    public sealed class State
    {
        public int schema;
        public string site;
        public int tick;
        public double coins, earned;
        public int served, season, zones, goal, parking, parkingAt, nextVanAt, nextItem, nextVan, ticket;
        public uint seed;
        public double rating;
        public int boostThrough;
        public double lastUtc;
        public string name;
        public bool hintSeen, reducedMotion;
        public double[] income;
        public WalletState wallet;
        public List<Item> items;
        public List<Van> vans;
        public List<Carrier> carriers;
        public FacilityState[] facilities;
    }

    // Ce que la partie raconte à l'image, au son et à l'interface.
    public sealed class Signal { public int index = -1; public bool parking, first; public double coins; public Van van; public Goal goal; public Quote quote; }

    public sealed class IncompatibleException : Exception { public IncompatibleException(string what) : base("Sauvegarde incompatible · " + what) { } }
}
