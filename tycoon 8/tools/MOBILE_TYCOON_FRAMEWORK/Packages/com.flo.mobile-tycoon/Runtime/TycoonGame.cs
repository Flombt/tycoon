using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MobileTycoon
{
    [DisallowMultipleComponent]
    public sealed class TycoonGame : MonoBehaviour
    {
        [SerializeField] TextAsset definition;
        [SerializeField] VisualTheme theme;
        [SerializeField] Camera lens;
        [SerializeField] UIDocument document;

        readonly FixedStepper stepper = new();
        SiteArchive archive;
        TycoonSession session;
        TycoonWorld world;
        TycoonCamera field;
        TycoonHud hud;
        WorldGestures gestures;
        Action step;
        bool paused, focusLost, appPaused, dirty, initialized;
        long pendingResumeAt;
        float nextSave;
        int selection = -1;
        public TycoonSession Session => session;
        public event Action<TycoonSession> SessionChanged;
        public event Action<SiteEvent> SiteChanged;

        bool Suspended => focusLost || appPaused;
        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = 60;
            try
            {
                var site = SiteDefinition.Read(definition.text);
                hud = new TycoonHud(document.rootVisualElement, theme, site, this);
                world = new TycoonWorld(site, theme, transform, lens);
                field = new TycoonCamera(lens, world.Extent, theme);
                gestures = new WorldGestures(field, hud.BlocksWorld, Pick);
                string folder = Path.Combine(Application.persistentDataPath, "Tycoon", site.id);
                archive = new SiteArchive(folder);
                SetSession(archive.Load(site));
                initialized = true;
                if (archive.Recovered) hud.Notify("Révision de secours chargée");
                if (session.LastUtc > 0) Resume();
                else nextSave = Time.unscaledTime + 12;
                dirty = true;
                hud.Refresh(session, selection, paused);
                Debug.Log($"Mobile Tycoon prêt · {site.id} · révision de jeu au pas {session.Tick}");
            }
            catch (Exception e)
            {
                gestures?.Dispose();
                gestures = null;
                archive?.Dispose();
                archive = null;
                hud?.Fatal("Ouverture impossible · " + e.Message);
                Debug.LogException(e);
                enabled = false;
            }
        }

        void SetSession(TycoonSession value)
        {
            if (session != null) session.Changed -= Changed;
            session = value;
            session.Changed += Changed;
            step = session.Step;
            SessionChanged?.Invoke(session);
        }

        void Update()
        {
            hud.SafeArea();
            if (Suspended) { gestures.Poll(true); return; }
            if (Keyboard.current?.homeKey.wasPressedThisFrame == true) Recenter();
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseSheet();
            gestures.Poll(false);

            bool frozen = paused || pendingResumeAt > 0;
            stepper.Advance(Time.unscaledDeltaTime, frozen, step);
            field.Update(Time.unscaledDeltaTime, session.ReducedMotion);
            world.Draw(session, frozen ? 1 : stepper.Interpolation, frozen);
            hud.Refresh(session, selection, paused);

            if (Time.unscaledTime >= nextSave)
            {
                if (pendingResumeAt > 0) Resume();
                else if (dirty || !paused) Save(false);
            }
        }

        void Pick(Vector2 position)
        {
            int index = world.Pick(lens.ScreenPointToRay(position));
            if (index >= 0) Select(index);
            else CloseSheet();
        }

        internal void Select(int facility)
        {
            selection = facility;
            hud.ShowFacility();
            var point = session.Site.facilities[facility].Position;
            var groundForward = Vector3.ProjectOnPlane(lens.transform.forward, Vector3.up).normalized;
            field.Aim(point - groundForward * 2.4f, 9.2f, session.ReducedMotion);
        }

        internal void Recenter()
        {
            CloseSheet();
            field.Reset(session.ReducedMotion);
        }

        internal void CloseSheet()
        {
            selection = -1;
            hud.CloseSheet();
        }

        internal void Purchase(Offer offer)
        {
            if (initialized && !Suspended && pendingResumeAt == 0 && session.Buy(offer)) Save(false);
        }

        internal void TogglePause() => paused = !paused;

        internal void SetReducedMotion(bool value)
        {
            if (!initialized || session.ReducedMotion == value) return;
            session.ReducedMotion = value;
            Save(false);
        }

        internal void Save(bool announce)
        {
            if (!initialized) return;
            if (pendingResumeAt > 0) { Resume(); return; }
            try
            {
                session.MarkTime(Now);
                archive.Save(session);
                dirty = false;
                nextSave = Time.unscaledTime + 12;
                hud.Storage("Partie enregistrée");
                if (announce) hud.Notify("Partie enregistrée");
            }
            catch (Exception e)
            {
                nextSave = Time.unscaledTime + 3;
                dirty = true;
                hud.Storage("Échec d’enregistrement · nouvelle tentative");
                Debug.LogWarning(e.Message);
            }
        }

        void Resume()
        {
            if (pendingResumeAt == 0) pendingResumeAt = Now;
            try
            {
                // Commit the wallet and timestamp together before exposing credit.
                var candidate = new TycoonSession(session.Site, JsonUtility.FromJson<TycoonState>(session.Snapshot()));
                long credit = candidate.CreditAbsence(pendingResumeAt);
                archive.Save(candidate);
                SetSession(candidate);
                pendingResumeAt = 0;
                nextSave = Time.unscaledTime + 12;
                hud.Storage("Partie enregistrée");
                if (credit > 0) hud.Notify("Revenus hors ligne  +" + TycoonHud.Money(credit));
            }
            catch (Exception e)
            {
                nextSave = Time.unscaledTime + 3;
                hud.Storage("Reprise en attente d’enregistrement");
                hud.Notify("Reprise en attente d’enregistrement");
                Debug.LogWarning(e.Message);
            }
        }

        void Changed(SiteEvent e)
        {
            dirty = true;
            if (e.Kind == SiteEventKind.Served && !session.ReducedMotion) world.Receipt(e.Facility);
            if (e.Kind == SiteEventKind.Opened) hud.Notify(session.Site.facilities[e.Facility].label + " · travaux terminés");
            SiteChanged?.Invoke(e);
        }

        void OnApplicationFocus(bool focused)
        {
            bool before = Suspended;
            focusLost = !focused;
            SuspensionChanged(before);
        }

        void OnApplicationPause(bool pausedBySystem)
        {
            bool before = Suspended;
            appPaused = pausedBySystem;
            SuspensionChanged(before);
        }

        void SuspensionChanged(bool before)
        {
            if (!initialized || before == Suspended) return;
            gestures.Cancel();
            if (Suspended) Save(false);
            else Resume();
        }

        void OnApplicationQuit()
        {
            // The pause callback already checkpointed the start of this absence.
            if (initialized && !Suspended) Save(false);
        }

        void OnDestroy()
        {
            if (initialized && !Suspended && dirty) Save(false);
            gestures?.Dispose();
            archive?.Dispose();
        }
    }
}
