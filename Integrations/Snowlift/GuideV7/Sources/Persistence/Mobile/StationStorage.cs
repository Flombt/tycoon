using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace Snowlift
{
    // L'absence ne fait pas tourner la station. On peut devoir reporter
    // son versement si le disque était indisponible au retour.
    public sealed partial class StationSimulation
    {
        internal void CreditSavedAbsence(long amount)
        {
            if(amount<0)throw new ArgumentOutOfRangeException(nameof(amount));
            s.coinsCents=checked(s.coinsCents+amount);
        }
    }

    public sealed partial class StationEntrance
    {
        ValleyArchive archive;
        IValleyClock clock=new ValleyClock();
        Task<long> writer;
        long writerTick; // Tick exact du snapshot envoyé au disque.
        long nextPeriodic, deferredCredit, deferredSeconds, notifyCredit, suspendedAt, retryAfter;
        bool saveRequested,saveWarning,storageDetached;
        bool StorageDisabled => storageDetached || MaximumMode;
        int previousProfile;
        ValleyPreferences previousOptions;
        string storageNotice;
        ValleyPreferences currentPrefs;
        readonly int[] guideFlags = new int[3];
        readonly long[] guideStartTicks = new long[3];
        internal int GuideFlags => guideFlags[profile];
        internal long GuideStartTick => guideStartTicks[profile];
        internal void SetGuide(int flags, long start)
        {
            if (MaximumMode || profile != 1) return;
            if (guideFlags[profile] == flags && guideStartTicks[profile] == start) return;
            guideFlags[profile] = flags;
            guideStartTicks[profile] = start;
            RequestSave();
        }
        internal void TraceGuide(string value) => TraceRun("Guide " + value);
        public long LastAbsenceCents { get; private set; }
        public string SaveStatus { get; private set; }
        public bool StorageProblem => saveWarning;
        public string ArchiveFolder {get;private set;}
        const int AutosaveTicks=5*Balance.Hz;

        // Le format 16 possède ses propres fichiers. Le retour à une autre
        // version reste possible, même après le premier enregistrement ici.
        internal static string GroupProfiles(string home)
        {
            string target = Path.Combine(home, "Stations-Groupes");
            if (Directory.Exists(target)) return target;
            string station = Path.Combine(home, "Stations");
            string oldEdition = Path.Combine(home, "Stations-Epiceas");
            if (!Directory.Exists(station) && !Directory.Exists(oldEdition)) return target;

            string stage = target + "-import-" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(stage);
            string[] extensions = { "", ".reprise", ".bak" };
            try
            {
                foreach (string name in new[] { "essai.sav", "normale.sav" })
                {
                    bool main = Array.Exists(extensions, suffix => File.Exists(Path.Combine(station, name + suffix)));
                    string source = main ? station : oldEdition;
                    string file = Path.Combine(source, "partie.lock");
                    using var guard = File.Exists(file) ? File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
                    foreach (string suffix in extensions)
                    {
                        string before = Path.Combine(source, name + suffix);
                        if (!File.Exists(before)) continue;
                        if (!main)
                        {
                            // Le second dossier est un recours par profil. Une partie
                            // exclusive à ce jeu reste disponible dans son édition.
                            try { ValleyFormat.Decode(File.ReadAllBytes(before), name == "essai.sav", out _); }
                            catch (Exception e) when (e is InvalidDataException || e is ArgumentException ||
                                e is ArchiveException || e is OverflowException) { continue; }
                        }
                        File.Copy(before, Path.Combine(stage, name + suffix));
                    }
                }
                Directory.Move(stage, target);
            }
            catch (IOException) when (Directory.Exists(target)) { /* autre lancement terminé */ }
            finally
            {
                if (Directory.Exists(stage))
                {
                    foreach (var path in Directory.GetFiles(stage)) File.Delete(path);
                    Directory.Delete(stage);
                }
            }
            return target;
        }

        internal static string ShopProfiles(string home)
        {
            string target = Path.Combine(home, "Stations-Joyaux");
            if (Directory.Exists(target)) return target;
            string source = GroupProfiles(home);
            if (!Directory.Exists(source)) return target;
            string stage = target + "-import-" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(stage);
            try
            {
                string mutex = Path.Combine(source,"partie.lock");
                using var guard = File.Exists(mutex) ? File.Open(mutex, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
                foreach (string profile in new[]{"essai.sav","normale.sav"})
                    foreach (string ext in new[]{"",".reprise",".bak"})
                    {
                        string path = Path.Combine(source,profile+ext);
                        if (File.Exists(path)) File.Copy(path,Path.Combine(stage,profile+ext));
                    }
                Directory.Move(stage,target);
            }
            catch (IOException) when (Directory.Exists(target)) { }
            finally
            {
                if (Directory.Exists(stage))
                {
                    foreach (string path in Directory.GetFiles(stage)) File.Delete(path);
                    Directory.Delete(stage);
                }
            }
            return target;
        }

        string SaveLocation()
        {
#if UNITY_EDITOR
            if(Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(),"-runTests")>=0)return null;
            string home = Application.persistentDataPath;
            return ValleyArchive.CopyMigrationSource(Path.Combine(home, "Atelier"),
                Path.Combine(home, "Atelier-v" + StationSave.CurrentVersion));
#else
            string bank=Arg("-snowlift-banc");
            if(!string.IsNullOrEmpty(bank))
            {
                if(bank.Length>64 || Array.Exists(bank.ToCharArray(),c=>!(char.IsLetterOrDigit(c)||c=='-'||c=='_')))
                    throw new ArgumentException("Nom de partie de recette invalide");
                return Path.Combine(Path.GetTempPath(),"Snowlift-Recette","v"+StationSave.CurrentVersion,bank);
            }
#if SNOWLIFT_REVIEW
            string review=Arg("-snowlift-review");
            if(!string.IsNullOrEmpty(review))return Path.Combine(review,"Sauvegardes");
#endif
            if(audit || Application.isBatchMode || captureDirectory!=null)
                return Path.Combine(Path.GetTempPath(),"Snowlift-Recette",Guid.NewGuid().ToString("N"));
            string home = Application.persistentDataPath;
            string target = Path.Combine(home, "Stations-Guide-V7");
            return Directory.Exists(target) ? target : ValleyArchive.CopyMigrationSource(ShopProfiles(home), target);
#endif
        }

        void LoadProfiles()
        {
            if (MobilePresentation.PublicEdition) profile=1;
            sessions[0]=StationSimulation.NewProfile(true);
            sessions[1]=StationSimulation.NewProfile(false);
#if !UNITY_EDITOR
            profile=1;
#endif
            try
            {
#if SNOWLIFT_REVIEW
                InitReviewClock();
#endif
                string location=SaveLocation();
                storageDetached=location==null;
                if(!StorageDisabled)
                {
                    profile=1; // Mode carrière en cas d'échec de l'ouverture du disque.
                    LoadArchive(location);
                }
            }
            catch(Exception e){SaveError(e,"Ouverture");}
            if (Arg("-snowlift-silence")=="oui") MusicEnabled=SoundEnabled=false;
        }

        void LoadArchive(string location)
        {
            ArchiveFolder=location;
            archive=new ValleyArchive(location);
            bool trial=archive.ChooseTrialForEdition(MobilePresentation.PublicEdition);
            if(archive.Unavailable(!trial))
                storageNotice=archive.Newer(!trial)?"Autre partie incompatible · fichiers protégés":"Autre partie illisible · fichiers conservés";
            long now=clock.Seconds;
            try{UseProfile(archive.Open(trial,now));}
            catch(Exception e)
            {
                if(!archive.Unavailable(trial))
                {
                    var copy=archive.ReadCopy(trial);
                    var current=StationSimulation.Restore(copy.state);
                    var candidate=StationSimulation.Restore(copy.state);
                    deferredCredit=candidate.ApplyAbsenceCents(now);
                    deferredSeconds=Math.Min(7200, now-copy.state.lastUtc);
                    current.MarkTime(now);
                    UseProfile(new LoadedValley(current,copy.options,0,copy.revision,false,false));
                }
                SaveError(e,"Ouverture");
            }
        }

        void UseProfile(LoadedValley file)
        {
            profile=file.Game.Unlimited?0:1;
            sessions[profile]=file.Game;
            ApplyOptions(file.Options);
            LastAbsenceCents=file.Credit;
            notifyCredit=file.Credit;
            if(file.Recovered)storageNotice="Partie récupérée depuis le secours";
            else if(file.Migrated)storageNotice="Ancienne partie mise à jour";
            saveRequested=false;
            SaveSuccess(file.Revision,file.Game.Tick);
        }

        ValleyPreferences Options()=>new ValleyPreferences{
            name=StationName,hintSeen=HintSeen,reduced=ReducedMotion,
            guideFlags=GuideFlags,guideStartTick=GuideStartTick,
            visitor=FollowId,returnCenter=beforeFollow,returnWidth=beforeWidth,
            followWidth=FollowId>0?(focusing?toWidth:field.Width):0,
            largeText=hud!=null?hud.LargeText:currentPrefs?.largeText??false,
            music=MusicEnabled,effects=SoundEnabled,particles=ParticlesEnabled,
            musicVolume=MusicVolume,effectsVolume=SoundVolume
        };

        void ResumeVisitor()
        {
            if(currentPrefs==null || currentPrefs.visitor==0 || StorageDisabled)return;
            var rider=simulation.FindVisitor(currentPrefs.visitor);
            // Un suivi reste valable pendant un passage sous l'abri,
            // dans la galerie du parking ou dans le vestiaire des bains.
            if(rider==null || !rider.Trackable)return;
            FollowId=rider.Id;
            followBus=rider.ByBus;
            bool stored=currentPrefs.returnWidth>=8;
            beforeFollow=stored?currentPrefs.returnCenter:field.Origin;
            beforeWidth=stored?currentPrefs.returnWidth:ValleyCamera.HomeWidth;
            focusing=centerOnSheet=returnFromService=false;
            field.Set(rider.Position+Vector3.up*.62f,currentPrefs.followWidth>=8?currentPrefs.followWidth:9.25f);
            TraceRun("Suivi repris "+FollowId+" siège "+rider.ChairId+" place "+rider.Seat);
        }

        void ApplyOptions(ValleyPreferences p)
        {
            currentPrefs=p;
            names[profile]=p.name;
            hints[profile]=p.hintSeen;
            guideFlags[profile]=p.guideFlags & WelcomeGuideFlow.StoredFlags;
            guideStartTicks[profile]=Math.Max(0,p.guideStartTick);
            ReducedMotion=p.reduced;
            ParticlesEnabled=p.particles;
            bool audible=Arg("-snowlift-silence")!="oui";
            MusicEnabled=p.music && audible; SoundEnabled=p.effects && audible;
            MusicVolume=p.musicVolume;SoundVolume=p.effectsVolume;
            if(hud!=null)hud.LargeText=p.largeText;
        }

        bool PrefsChanged()=>currentPrefs==null || currentPrefs.name!=StationName ||
            currentPrefs.hintSeen!=HintSeen || currentPrefs.guideFlags!=GuideFlags ||
            currentPrefs.guideStartTick!=GuideStartTick || currentPrefs.visitor!=FollowId || currentPrefs.largeText!=hud.LargeText ||
            currentPrefs.reduced!=ReducedMotion || currentPrefs.particles!=ParticlesEnabled ||
            currentPrefs.music!=MusicEnabled || currentPrefs.effects!=SoundEnabled ||
            currentPrefs.musicVolume!=MusicVolume || currentPrefs.effectsVolume!=SoundVolume;

        void SaveError(Exception e,string phase)
        {
            if(audit)Debug.LogWarning("SNOWLIFT Sauvegarde "+phase+" "+e.GetType().Name+" "+e.Message);
            string reason=e is ArchiveException a?a.Message:
                archive==null?"Sauvegarde inaccessible – session provisoire, relance le jeu":
                "Échec de sauvegarde – nouvel essai automatique";
            if(!saveWarning || phase!="Auto")storageNotice=reason;
            saveWarning=true;
            SaveStatus=reason;
            saveRequested=true;
            retryAfter=(simulation?.Tick??0)+5*Balance.Hz;
        }
        void SaveSuccess(long rev,long tick)
        {
            // Compter depuis le snapshot durable, pas depuis la fin de l'écriture.
            nextPeriodic=tick+AutosaveTicks;
            retryAfter=0;
            if(saveWarning)storageNotice="Sauvegarde rétablie";
            saveWarning=archive!=null && archive.MirrorWarning;
            SaveStatus=saveWarning?"Copie de reprise indisponible":"Partie enregistrée";
            if(saveWarning)storageNotice=SaveStatus;
            if(audit)TraceRun("Révision "+rev);
        }
        void StorageFeedback()
        {
            if(hud==null || (storageNotice==null && notifyCredit==0))return;
            if(storageNotice!=null)
                hud.ShowMessage(storageNotice+(notifyCredit>0?" · Absence +"+HudText.Cents(notifyCredit):""));
            else if(simulation.Wallet.baseCash == 0) hud.ShowAbsenceCents(notifyCredit);
            storageNotice=null;notifyCredit=0;
        }

        // L'ancien état reste actif si le support est indisponible. Ne pas
        // envoyer une deuxième demande d'enregistrement à la notification.
        string CommitSeason(StationSimulation candidate)
        {
            if(StorageDisabled)return null;
            if(archive==null || Suspended || deferredCredit!=0)
                return "Saison conservée · vérifie la sauvegarde dans Réglages";
            EndWrite();
            try
            {
                var prefs=Options();
                prefs.visitor=0;
                prefs.returnWidth=prefs.followWidth=0;
                prefs.returnCenter=Vector3.zero;
                var revision=archive.Save(candidate,prefs,clock.Seconds);
                currentPrefs=prefs;
                saveRequested=false;
                SaveSuccess(revision,candidate.Tick);
                return null;
            }
            catch(Exception e)
            {
                SaveError(e,"Saison");
                storageNotice=null;
                return "Saison conservée · enregistrement impossible";
            }
        }

        void RequestSave()=>saveRequested=true;
        void ObserveDecision(StationEvent e)
        {
            if(e.Kind==StationEventKind.Season)BeginInauguration();
            if(e.Kind==StationEventKind.Bought ||
                e.Kind==StationEventKind.Opened)RequestSave();
        }

        // Les copies en file ne dépendent d'aucune donnée de scène. Un appui
        // prolongé ne produit pas une file croissante de sauvegardes périmées.
        void EndWrite()
        {
            if(writer==null)return;
            var job=writer; writer=null;
            try
            {
                SaveSuccess(job.GetAwaiter().GetResult(),writerTick);
                if(audit)TraceRun("Auto durable tick="+writerTick);
            }
            catch(Exception ex){SaveError(ex,"Auto");}
        }

        void StoreAfterStep()
        {
            if(archive==null || StorageDisabled || Suspended)return;
            if(writer!=null)
            {
                if(!writer.IsCompleted)return;
                EndWrite();
            }
            if(simulation.Tick<retryAfter)return;
            if(!saveRequested && simulation.Tick<nextPeriodic && !PrefsChanged())return;
            if(deferredCredit>0){SaveNow("Auto");return;}
            try
            {
                long time=clock.Seconds;
                currentPrefs=Options();
                var next=ValleyRecord.Capture(simulation,currentPrefs,time);
                simulation.MarkTime(time);
                writerTick=next.state.tick;
                // Un seul enregistrement à la fois, sans file de snapshots périmés.
                // Les décisions importantes mettent aussi à jour la copie de reprise.
                var target=archive;
                bool mirror=saveRequested || target.MirrorWarning;
                saveRequested=false;
                writer=Task.Run(()=>target.Publish(next,mirror));
            }
            catch(Exception ex){SaveError(ex,"Auto");}
        }

        bool SaveNow(string phase)
        {
            if(StorageDisabled || simulation==null)return true;
            if(archive==null){storageNotice=SaveStatus;return false;}
            EndWrite();
            try
            {
                long time=Suspended?suspendedAt:clock.Seconds;
                currentPrefs=Options();
                var next=ValleyRecord.Capture(simulation,currentPrefs,time);
                next.state.coinsCents=checked(next.state.coinsCents+deferredCredit);
                next.state.wallet.RememberReturn(deferredCredit,deferredSeconds);
                long rev=archive.Publish(next,true);
                simulation.MarkTime(time);
                if(deferredCredit>0)
                {
                    simulation.CreditSavedAbsence(deferredCredit);
                    simulation.Wallet.RememberReturn(deferredCredit,deferredSeconds);
                    deferredSeconds=0;
                    LastAbsenceCents=deferredCredit;
                    notifyCredit+=deferredCredit;
                    deferredCredit=0;
                }
                saveRequested=false;
                SaveSuccess(rev,next.state.tick);
                return true;
            }
            catch(Exception e){SaveError(e,phase);return false;}
        }

        public void Save()
        {
            if(SaveNow("Manuelle") && !StorageDisabled)storageNotice=SaveStatus;
            StorageFeedback();
        }

        // Le bouton Android ne quitte que si une sauvegarde réelle a été publiée.
        internal bool TrySaveForExit()
        {
            if (StorageDisabled || simulation == null || archive == null) return false;
            bool saved = SaveNow("Fermeture");
            StorageFeedback();
            return saved;
        }

        internal bool ResetProgress(StationSimulation expected)
        {
            if (MaximumMode || Suspended || expected != simulation || (!StorageDisabled && archive == null)) return false;
            EndWrite();
            var fresh = StationSimulation.NewProfile(simulation.Unlimited);
            fresh.KeepWallet(simulation);
            var prefs = Options();
            prefs.name = new ValleyPreferences().name;
            prefs.hintSeen = false;
            prefs.guideFlags = 0;
            prefs.guideStartTick = 0;
            prefs.visitor = 0;
            prefs.returnCenter = default;
            prefs.returnWidth = prefs.followWidth = 0;
            long revision;
            try
            {
                // Commit and verify the replacement before retiring the live station.
                revision = StorageDisabled ? 0 : archive.Save(fresh, prefs, clock.Seconds);
            }
            catch(Exception e)
            {
                SaveError(e, "Réinitialisation");
                StorageFeedback();
                return false;
            }
            CancelAll();
            ClearViews();
            deferredCredit = notifyCredit = retryAfter = 0;
            storageNotice = null;
            UseProfile(new LoadedValley(fresh, prefs, 0, revision, false, false));
            Recenter();
            ActivateProfile();
            return true;
        }

        void EnterMaximum()
        {
            sessions[MaximumProfile] = StationSimulation.CreateMaximum();
            previousOptions = Options();
            previousProfile = profile;
            profile = MaximumProfile;
            names[profile] = previousOptions.name;
            hints[profile] = true;
        }

        internal bool ToggleMaximum()
        {
            if (MobilePresentation.PublicEdition || Suspended) return false;
            CancelAll();
            if (!MaximumMode)
            {
                if (!SaveNow("Bascule")) { StorageFeedback(); return false; }
                EnterMaximum();
            }
            else
            {
                profile = previousProfile;
                sessions[MaximumProfile] = null;
                ApplyOptions(previousOptions);
                previousOptions = null;
            }
            ClearViews();
            Recenter();
            ActivateProfile();
            return true;
        }

        public void SwitchProfile()
        {
            if(MobilePresentation.PublicEdition || Suspended)return;
            if (MaximumMode && (!ToggleMaximum() || !simulation.Unlimited)) return;
            CancelAll();
            if(StorageDisabled)
            {
                ClearViews();
                profile=1-profile;
            }
            else
            {
                if(!SaveNow("Bascule")){StorageFeedback();return;}
                try
                {
                    // Basculer de portefeuille ne constitue pas une absence.
                    var next=archive.Open(profile!=0,clock.Seconds,false);
                    ClearViews();
                    UseProfile(next);
                }
                catch(Exception e)
                {
                    storageNotice=e is ArchiveException a?a.Message:"Changement impossible · partie conservée";
                    StorageFeedback();return;
                }
            }
            Recenter();
            ActivateProfile();
        }

        void ChangeSuspension(bool wasSuspended)
        {
            lastReal=Time.unscaledTimeAsDouble;
            if(Suspended==wasSuspended || simulation==null)return;
            if(Suspended)
            {
                sound?.Suspend();
                CancelAll();
                suspendedAt=clock.Seconds;
                simulation.MarkTime(suspendedAt);
                reminderSnapshotSaved=SaveNow("Suspension");
                return;
            }
            // Un périphérique peut finir de livrer ses entrées en arrière-plan.
            CancelAll();
            if(StorageDisabled || archive==null)return;
            LastAbsenceCents=0;
            try
            {
                // Capture le montant une seule fois, sans déplacer de passager.
                // En cas d'échec, il reste en attente jusqu'au prochain succès.
                var copy=StationSimulation.Restore(simulation.Export());
                long time=clock.Seconds;
                long before=copy.LastMark;
                long credit=copy.ApplyAbsenceCents(time);
                if (credit > 0) deferredSeconds=Math.Min(7200,deferredSeconds + time-before);
                deferredCredit=checked(deferredCredit+credit);
                simulation.MarkTime(time);
                SaveNow("Retour");
            }
            catch(Exception ex){SaveError(ex,"Retour");}
            ResumeStationReminder();
        }

        void ReleaseArchive()
        {
            EndWrite();
            archive?.Dispose();
            archive=null;
        }

#if UNITY_EDITOR
        public ValleyArchive TestStorage=>archive;
        public void AttachTestStorage(string folder,IValleyClock testClock)
        {
            CancelAll();
            ClearViews();
            ReleaseArchive();
            appPaused=lostFocus=storageDetached=saveWarning=saveRequested=false;
            clock=testClock;
            deferredCredit=notifyCredit=retryAfter=0;
            storageNotice=null;
            LoadArchive(folder);
            ActivateProfile();
            hud.Refresh();
        }
        public void TestFocus(bool focused)
        {
            bool before=Suspended;
            lostFocus=!focused;
            ChangeSuspension(before);
        }
        public void TestPause(bool pause)=>OnApplicationPause(pause);
        public void TestAutosave(){StoreAfterStep();EndWrite();}
        public void TestBeginAutosave()=>StoreAfterStep();
        public void TestCompleteAutosave()=>EndWrite();
        public long TestNextAutosaveTick=>nextPeriodic;
        public bool TestHasPendingWrite=>writer!=null;
        public void DetachTestStorage()
        {
            ReleaseArchive();storageDetached=true;
        }
#endif
    }
}
