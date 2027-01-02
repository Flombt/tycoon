using System;
using System.IO;

namespace Snowlift
{
    // Écritures sérialisées. Une révision croissante dans les deux fichiers
    // indique lequel a été activé le plus récemment, sans fichier de sélection
    // à synchroniser. Les parties n'échangent ni pièces ni préférences.
    public sealed class ValleyArchive : IDisposable
    {
        sealed class Slot
        {
            public string path;
            public ValleyRecord last;
            public byte[] previous,backup,mirror;
            public bool recovered,migrated,blocked,protectedVersion,invalidBackup,invalidMirror;
            public Slot(string file){path=file;}
        }

        const int MaxLength=16*1024*1024;
        readonly Slot[] slots;
        readonly FileStream ownership;
        readonly object gate=new object();
        long revision;
        bool disposed;
        public bool MirrorWarning {get;private set;}
        public bool SelectedTrial {get;private set;}
        public bool ChooseTrialForEdition(bool publicEdition) => !publicEdition && SelectedTrial;
        public long Revision {get{lock(gate)return revision;}}
        public bool Unavailable(bool trial)=>Get(trial).blocked;
        public bool Newer(bool trial)=>Get(trial).protectedVersion;
        public string FileName(bool trial)=>Get(trial).path;
        Slot Get(bool trial)=>slots[trial?0:1];
#if UNITY_EDITOR
        public Action<string> BeforePublish;
        public Action<string,string> BeforeInstall;
#endif
        public ValleyArchive(string directory)
        {
            if(string.IsNullOrWhiteSpace(directory))throw new ArgumentException(nameof(directory));
            string full=Path.GetFullPath(directory);
            Directory.CreateDirectory(full);
            ownership=new FileStream(Path.Combine(full,"partie.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            try
            {
                slots=new[]{new Slot(Path.Combine(full,"essai.sav")),new Slot(Path.Combine(full,"normale.sav"))};
                Inspect(slots[0],true);
                Inspect(slots[1],false);
                long Score(Slot s)=>s.blocked?-2:s.last?.revision??-1;
                long trial=Score(slots[0]), normal=Score(slots[1]);
                // A brand new player starts the normal career. Existing revision ordering is unchanged.
                SelectedTrial=trial>normal || (trial==normal && trial!=-1);
                revision=Math.Max(0,Math.Max(trial,normal));
            }
            catch{ownership.Dispose();throw;}
        }

        // L'ancienne edition garde ses fichiers pour un retour arriere. L'import engage
        // les deux profils et tous leurs secours ensemble, une fois la copie complete.
        internal static string CopyMigrationSource(string source, string destination)
        {
            if (Directory.Exists(destination) || !Directory.Exists(source)) return destination;
            using var sourceLock = new FileStream(Path.Combine(source, "partie.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            if (Directory.Exists(destination)) return destination;
            string stage = destination + ".migration-" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(stage);
            try
            {
                foreach (string profile in new[] { "essai.sav", "normale.sav" })
                    foreach (string suffix in new[] { "", ".reprise", ".bak" })
                    {
                        string file = profile + suffix;
                        string prior = Path.Combine(source, file);
                        if (File.Exists(prior)) Stage(Path.Combine(stage, file), Read(prior));
                    }
                Directory.Move(stage, destination);
            }
            finally
            {
                if (Directory.Exists(stage))
                {
                    foreach (string file in Directory.GetFiles(stage)) Discard(file);
                    Directory.Delete(stage);
                }
            }
            return destination;
        }

        static byte[] Read(string path)
        {
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if(file.Length>MaxLength)throw new IOException("Taille de fichier inattendue");
                var bytes=new byte[file.Length];int at=0;
                while(at<bytes.Length)
                {
                    int n=file.Read(bytes,at,bytes.Length-at);
                    if(n==0)throw new EndOfStreamException();
                    at+=n;
                }
                return bytes;
            }
        }

        static void Inspect(Slot s,bool trial)
        {
            bool any=false;
            foreach(string suffix in new[]{"",".reprise",".bak"})
            {
                string file=s.path+suffix;
                if(!File.Exists(file))continue;
                any=true;
                try
                {
                    var bytes=Read(file);
                    if(suffix=="")s.previous=bytes;
                    else if(suffix==".bak")s.backup=bytes;
                    else s.mirror=bytes;
                    var record=ValleyFormat.Decode(bytes,trial,out bool migrated);
                    if(s.last!=null&&record.revision<=s.last.revision)continue;
                    s.recovered=suffix!="";
                    s.migrated=migrated;
                    s.last=record;
                }
                catch(ArchiveException e)when(e.Newer){s.protectedVersion=true;}
                catch(Exception e)when(e is InvalidDataException || e is ArgumentException ||
                    e is OverflowException || e is FormatException || e is InvalidOperationException)
                {
                    s.invalidBackup|=suffix==".bak";
                    s.invalidMirror|=suffix==".reprise";
                }
                catch(IOException){s.blocked=true;}
                catch(UnauthorizedAccessException){s.blocked=true;}
            }
            s.blocked|=s.protectedVersion || (any && s.last==null);
        }

        void Check(Slot slot)
        {
            if(disposed)throw new ObjectDisposedException(nameof(ValleyArchive));
            if(slot.blocked)throw new ArchiveException(slot.protectedVersion?
                "Version différente. Fichiers protégés.":"Partie illisible. Fichiers conservés.",slot.protectedVersion);
        }
        public bool HasCopy(bool trial)
        {
            lock(gate){var s=Get(trial);Check(s);return s.last!=null;}
        }
        public ValleyRecord ReadCopy(bool trial)
        {
            lock(gate)
            {
                var s=Get(trial);
                Check(s);
                return s.last?.Copy()??ValleyRecord.Capture(StationSimulation.NewProfile(trial),new ValleyPreferences(),0);
            }
        }
        public LoadedValley Open(bool trial,long utc,bool creditAway=true)
        {
            lock(gate)
            {
                var s=Get(trial);
                var snapshot=ReadCopy(trial);
                bool recovery=s.recovered,migration=s.migrated;
                var restored=StationSimulation.Restore(snapshot.state);
                long credit=creditAway?restored.ApplyAbsenceCents(utc):0;
                restored.MarkTime(utc);
                var record=ValleyRecord.Capture(restored,snapshot.options,utc);
                var rev=Publish(record,true);
                return new LoadedValley(restored,snapshot.options,credit,rev,recovery,migration);
            }
        }
        public long Save(StationSimulation game,ValleyPreferences preferences,long utc,bool mirror=true)
        {
            var next=ValleyRecord.Capture(game,preferences,utc);
            long rev=Publish(next,mirror);
            game.MarkTime(utc);
            return rev;
        }

        static bool Equal(byte[] a,byte[] b)
        {
            if(a==null || b==null)return a==b;
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }

        static void Unchanged(string file,byte[] original)
        {
            var data=File.Exists(file)?Read(file):null;
            if(!Equal(data,original))throw new ArchiveException("Fichier modifié par une autre session.");
        }
        static void Stage(string path,byte[] bytes)
        {
            using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                output.Write(bytes,0,bytes.Length);
                output.Flush(true);
            }
        }

        static string Incident(string file)=>file+".incident-"+Guid.NewGuid().ToString("N");
        // Un lecteur de fichiers peut occuper brièvement le secours au moment
        // du remplacement. Réessayer la même révision, sans rejouer la partie.
        // Si un autre programme a changé un fichier, s'arrêter immédiatement.
        void Install(string source,string target,string backup,byte[] next,byte[] original,byte[] previousBackup)
        {
            for(int attempt=0;;attempt++)
            {
                if(attempt>0)System.Threading.Thread.Sleep(6<<(attempt-1));
                try
                {
                    if(attempt>0)
                    {
                        Unchanged(source,next);
                        Unchanged(target,original);
                        if(backup!=null)Unchanged(backup,previousBackup);
                    }
                    InstallOnce(source,target,backup);
                    return;
                }
                catch(Exception e)when(attempt<4 && !(e is ArchiveException) &&
                    (e is IOException || e is UnauthorizedAccessException))
                {
                    // Les blocages persistants sont signalés au terme des 90 ms.
                }
            }
        }

        void InstallOnce(string source,string target,string backup)
        {
#if UNITY_EDITOR
            BeforeInstall?.Invoke(source,target);
#endif
            if(!File.Exists(target)){File.Move(source,target);return;}
            try{File.Replace(source,target,backup,true);}
            catch(PlatformNotSupportedException)
            {
                // Si le port ne fournit pas Replace, la précédente révision
                // reste accessible sous le nom de secours pendant le renommage.
                string prior=backup??Incident(target);
                string retired=null;
                if(File.Exists(prior))
                {
                    retired=Incident(prior);
                    File.Move(prior,retired);
                }
                File.Move(target,prior);
                try{File.Move(source,target);}
                catch
                {
                    if(!File.Exists(target))File.Move(prior,target);
                    throw;
                }
                if(backup==null)Discard(prior);
                if(retired!=null)Discard(retired);
            }
        }
        static void Discard(string own)
        {
            try{File.Delete(own);}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
        }

        // Le paquet est déjà détaché du jeu. Après le remplacement, les
        // opérations auxiliaires ne peuvent plus invalider le crédit commis.
        internal long Publish(ValleyRecord record,bool mirror)
        {
            lock(gate)
            {
                bool trial=record.state.unlimited;
                var slot=Get(trial);
                Check(slot);
                record.revision=checked(revision+1);
                var bytes=ValleyFormat.Encode(record);
                string temp=slot.path+".tmp-"+Guid.NewGuid().ToString("N");
                try
                {
                    Stage(temp,bytes);
#if UNITY_EDITOR
                    BeforePublish?.Invoke(temp);
#endif
                    var read=Read(temp);
                    if(!Equal(bytes,read))throw new InvalidDataException("Écriture incomplète");
                    var verified=ValleyFormat.Decode(read,trial,out bool migrated);
                    if(migrated || verified.revision!=record.revision ||
                        verified.state.tick!=record.state.tick || verified.state.coinsCents!=record.state.coinsCents)
                        throw new InvalidDataException("Relecture différente");
                    string backup=slot.path+".bak";
                    Unchanged(slot.path,slot.previous);
                    Unchanged(backup,slot.backup);
                    if(mirror)Unchanged(slot.path+".reprise",slot.mirror);
                    if(slot.invalidBackup)
                    {
                        File.Move(backup,Incident(backup));
                        slot.backup=null;
                        slot.invalidBackup=false;
                    }
                    if(slot.recovered && slot.previous!=null)Install(temp,slot.path,Incident(slot.path),bytes,slot.previous,null);
                    else
                    {
                        Install(temp,slot.path,backup,bytes,slot.previous,slot.backup);
                        if(slot.previous!=null)slot.backup=slot.previous;
                    }
                    slot.last=verified;
                    slot.previous=read;
                    slot.recovered=slot.migrated=false;
                    SelectedTrial=trial;
                    revision=record.revision;
                    if(mirror)Mirror(slot,temp,bytes);
                    return revision;
                }
                finally{Discard(temp);}
            }
        }

        void Mirror(Slot slot,string temp,byte[] bytes)
        {
            try
            {
                Stage(temp,bytes);
                if(!Equal(Read(temp),bytes))throw new IOException("Copie incomplète");
                var target=slot.path+".reprise";
                Install(temp,target,slot.invalidMirror?Incident(target):null,bytes,slot.mirror,null);
                slot.invalidMirror=false;
                slot.mirror=bytes;
                MirrorWarning=false;
            }
            catch(Exception e)when(e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {MirrorWarning=true;}
        }

        public void Dispose()
        {
            lock(gate){disposed=true;ownership.Dispose();}
        }
    }
}
