using System;
using Stateless;

namespace Tycoon.Cycles
{
    public enum PhaseAttraction
    {
        Fermee,
        Embarquement,
        EnMouvement,
        Debarquement
    }

    /// <summary>
    /// Enchaîne les phases d'une attraction à partir des événements de sa simulation.
    /// La simulation fournit et conserve la phase, les occupants et les échéances.
    /// </summary>
    public sealed class CycleAttraction
    {
        private enum Signal
        {
            Ouvrir,
            Fermer,
            Partir,
            Arriver
        }

        private readonly StateMachine<PhaseAttraction, Signal> machine;

        public CycleAttraction(Func<PhaseAttraction> lirePhase, Action<PhaseAttraction> ecrirePhase)
        {
            machine = new StateMachine<PhaseAttraction, Signal>(
                lirePhase ?? throw new ArgumentNullException(nameof(lirePhase)),
                ecrirePhase ?? throw new ArgumentNullException(nameof(ecrirePhase)));
            machine.Configure(PhaseAttraction.Fermee)
                .Permit(Signal.Ouvrir, PhaseAttraction.Embarquement);
            machine.Configure(PhaseAttraction.Embarquement)
                .Permit(Signal.Partir, PhaseAttraction.EnMouvement)
                .Permit(Signal.Fermer, PhaseAttraction.Fermee);
            machine.Configure(PhaseAttraction.EnMouvement)
                .Permit(Signal.Arriver, PhaseAttraction.Debarquement);
            machine.Configure(PhaseAttraction.Debarquement)
                .Permit(Signal.Ouvrir, PhaseAttraction.Embarquement)
                .Permit(Signal.Fermer, PhaseAttraction.Fermee);
        }

        public PhaseAttraction Phase => machine.State;

        public bool Ouvrir() =>
            Phase == PhaseAttraction.Fermee && Appliquer(Signal.Ouvrir);

        public bool FermerAvantDepart(int embarques) =>
            Phase == PhaseAttraction.Embarquement && embarques == 0 && Appliquer(Signal.Fermer);

        public bool TenterDepart(int embarques, bool accesVerrouilles) =>
            embarques > 0 && accesVerrouilles && Appliquer(Signal.Partir);

        public bool TerminerTrajet() => Appliquer(Signal.Arriver);

        public bool TerminerDebarquement(int occupantsRestants, bool rouvrir) =>
            Phase == PhaseAttraction.Debarquement && occupantsRestants == 0 &&
            Appliquer(rouvrir ? Signal.Ouvrir : Signal.Fermer);

        private bool Appliquer(Signal signal)
        {
            if (!machine.CanFire(signal))
                return false;
            machine.Fire(signal);
            return true;
        }
    }
}
