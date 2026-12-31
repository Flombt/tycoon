// L'état de la ville, tel qu'il va dans la sauvegarde : mêmes noms et même forme que l'objet `e` du jeu web.
// Chaque classe décrit ses champs une seule fois ; le même passage sert à écrire et à relire.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ClesEnMain
{
    // Un trajet : liste plate x, z, x, z… Longueur et dernier tronçon sont gardés à côté, hors sauvegarde.
    public sealed class Trajet
    {
        public double[] p;
        internal double l; internal bool mesure; internal int k; internal double kb; internal double[] c; internal int cq;
        public Trajet(double[] p) { this.p = p; }
        public Trajet(List<double> p) { this.p = p.ToArray(); }
    }
    public struct Leg { public Trajet p; public int r; public Leg(Trajet p, int r) { this.p = p; this.r = r; } }

    // Écrit ou relit, champ par champ.
    public sealed class Flux
    {
        readonly StringBuilder b; readonly Dictionary<string, object> d; bool premier = true;
        public bool Lit => d != null;
        Flux(StringBuilder b) { this.b = b; }
        Flux(Dictionary<string, object> d) { this.d = d; }

        public static string Ecrire(IDecrit v) { var b = new StringBuilder(1 << 16); Objet(b, v); return b.ToString(); }
        static void Objet(StringBuilder b, IDecrit v) { b.Append('{'); v.Decrire(new Flux(b)); b.Append('}'); }
        public static T Lire<T>(string s) where T : IDecrit, new() => Objet<T>(Json.Lire(s));
        static T Objet<T>(object o) where T : IDecrit, new()
        {
            if (!(o is Dictionary<string, object> d)) throw new InvalidDataException("Sauvegarde incompatible · objet attendu");
            var v = new T(); v.Decrire(new Flux(d)); return v;
        }
        void Cle(string k) { if (!premier) b.Append(','); premier = false; Json.Ecrire(b, k); b.Append(':'); }
        bool A(string k, out object o) => d.TryGetValue(k, out o);
        static double Nb(object o, string k) => o is double v ? v : throw new InvalidDataException("Sauvegarde incompatible · " + k);

        public void N(string k, ref double v) { if (Lit) { if (A(k, out var o)) v = Nb(o, k); } else if (!double.IsNaN(v)) { Cle(k); b.Append(Js.Nombre(v)); } }
        public void N(string k, ref int v) { if (Lit) { if (A(k, out var o)) v = (int)Nb(o, k); } else { Cle(k); b.Append(v); } }
        public void N(string k, ref long v) { if (Lit) { if (A(k, out var o)) v = (long)Nb(o, k); } else { Cle(k); b.Append(v); } }
        public void N(string k, ref uint v) { if (Lit) { if (A(k, out var o)) v = (uint)Nb(o, k); } else { Cle(k); b.Append(v); } }
        public void O(string k, ref bool v, bool garde = false) { if (Lit) { if (A(k, out var o) && (!garde || o is bool)) v = o is bool x && x; } else { Cle(k); b.Append(v ? "true" : "false"); } }
        public void T(string k, ref string v) { if (Lit) { if (A(k, out var o)) v = o as string; } else if (v != null) { Cle(k); Json.Ecrire(b, v); } }
        // Un trajet absent s'écrit null ; `muet` le tait.
        public void P(string k, ref Trajet v, bool muet = false)
        {
            if (Lit) { if (A(k, out var o)) v = o is List<object> l ? Trajet(l, k) : muet ? v : null; }
            else if (v != null || !muet) { Cle(k); Trajet(v); }
        }
        static Trajet Trajet(List<object> l, string k)
        {
            var p = new double[l.Count];
            for (int i = 0; i < p.Length; i++) p[i] = Nb(l[i], k);
            return new Trajet(p);
        }
        void Trajet(Trajet v)
        {
            if (v == null) { b.Append("null"); return; }
            b.Append('[');
            for (int i = 0; i < v.p.Length; i++) { if (i > 0) b.Append(','); b.Append(Js.Nombre(v.p[i])); }
            b.Append(']');
        }
        public void Legs(string k, ref Leg[] v)
        {
            if (Lit)
            {
                if (!A(k, out var o) || !(o is List<object> l)) return;
                v = new Leg[l.Count];
                for (int i = 0; i < v.Length; i++) { var c = (List<object>)l[i]; v[i] = new Leg(Trajet((List<object>)c[0], k), (int)Nb(c[1], k)); }
                return;
            }
            Cle(k); b.Append('[');
            for (int i = 0; i < v.Length; i++) { if (i > 0) b.Append(','); b.Append('['); Trajet(v[i].p); b.Append(',').Append(v[i].r).Append(']'); }
            b.Append(']');
        }
        public void Nombres(string k, ref double[] v)
        {
            if (Lit) { if (A(k, out var o) && o is List<object> l) v = Trajet(l, k).p; }
            else { Cle(k); Trajet(new Trajet(v)); }
        }
        public void Entiers(string k, List<int> v)
        {
            if (Lit) { if (A(k, out var o) && o is List<object> l) { v.Clear(); foreach (var x in l) v.Add((int)Nb(x, k)); } }
            else { Cle(k); b.Append('[').Append(string.Join(",", v)).Append(']'); }
        }
        public void Textes(string k, List<string> v)
        {
            if (Lit) { if (A(k, out var o) && o is List<object> l) { v.Clear(); foreach (var x in l) v.Add(x as string); } }
            else { Cle(k); b.Append('['); for (int i = 0; i < v.Count; i++) { if (i > 0) b.Append(','); Json.Ecrire(b, v[i]); } b.Append(']'); }
        }
        public void Un<U>(string k, ref U v) where U : class, IDecrit, new()
        {
            if (Lit) { if (A(k, out var o)) v = o == null ? null : Objet<U>(o); }
            else { Cle(k); if (v == null) b.Append("null"); else Objet(b, v); }
        }
        public void Liste<U>(string k, List<U> v) where U : IDecrit, new()
        {
            if (Lit) { if (A(k, out var o) && o is List<object> l) { v.Clear(); foreach (var x in l) v.Add(Objet<U>(x)); } }
            else { Cle(k); Liste(v); }
        }
        void Liste<U>(List<U> v) where U : IDecrit { b.Append('['); for (int i = 0; i < v.Count; i++) { if (i > 0) b.Append(','); Objet(b, v[i]); } b.Append(']'); }
        public void Listes<U>(string k, List<List<U>> v) where U : IDecrit, new()
        {
            if (Lit)
            {
                if (!A(k, out var o) || !(o is List<object> l)) return;
                v.Clear();
                foreach (var x in l) { var r = new List<U>(); foreach (var y in (List<object>)x) r.Add(Objet<U>(y)); v.Add(r); }
            }
            else { Cle(k); b.Append('['); for (int i = 0; i < v.Count; i++) { if (i > 0) b.Append(','); Liste(v[i]); } b.Append(']'); }
        }
    }
    public interface IDecrit { void Decrire(Flux f); }

    public sealed class EtatLieu : IDecrit
    {
        public string id; public int niveau, a = 1, b = 1; public long fin, debut; public int ventes; public double recettes;
        public void Decrire(Flux f) { f.T("id", ref id); f.N("niveau", ref niveau); f.N("a", ref a); f.N("b", ref b); f.N("fin", ref fin); f.N("debut", ref debut); f.N("ventes", ref ventes); f.N("recettes", ref recettes); }
    }
    public sealed class EtatUnite : IDecrit
    {
        public string e = "libre"; public int client; public long depuis, fin; public int camion;
        public void Vider() { e = "libre"; client = 0; depuis = fin = 0; camion = 0; }
        public void Decrire(Flux f) { f.T("e", ref e); f.N("client", ref client); f.N("depuis", ref depuis); f.N("fin", ref fin); f.N("camion", ref camion); }
    }
    // Quelqu'un qui marche. att : instant où il s'est arrêté au bord, 0 s'il avance.
    public abstract class Marcheur { public int id; public Trajet pts; public double s; public long att; }
    public sealed class Client : Marcheur, IDecrit
    {
        public int n, air, place, auto; public string ph = "venir"; public long jusqua, depuis;
        public int rang, lieu = -1, unite = -1, agent, voiture, quai = -1, humeur; public bool vente; public double bonus = 1;
        public double x = double.NaN, z = double.NaN, suite = double.NaN, zone = double.NaN; public int bureau;
        public void Decrire(Flux f)
        {
            f.N("id", ref id); f.N("n", ref n); f.N("air", ref air); f.N("place", ref place); f.N("auto", ref auto); f.T("ph", ref ph); f.P("pts", ref pts); f.N("s", ref s);
            f.N("jusqua", ref jusqua); f.N("depuis", ref depuis); f.N("rang", ref rang); f.N("lieu", ref lieu); f.N("unite", ref unite); f.N("agent", ref agent);
            f.N("voiture", ref voiture); f.N("quai", ref quai); f.O("vente", ref vente); f.N("bonus", ref bonus); f.N("humeur", ref humeur);
            f.N("x", ref x); f.N("z", ref z); f.N("suite", ref suite); f.N("zone", ref zone); f.N("bureau", ref bureau); f.N("att", ref att);
        }
    }
    public sealed class Agent : Marcheur, IDecrit
    {
        public string ph = "pause"; public double x = -1, z = 1.4; public int client, bureau = -1, air;
        public void Decrire(Flux f) { f.N("id", ref id); f.T("ph", ref ph); f.P("pts", ref pts); f.N("s", ref s); f.N("client", ref client); f.N("bureau", ref bureau); f.N("air", ref air); f.N("x", ref x); f.N("z", ref z); f.N("att", ref att); }
    }
    public sealed class Vehicule : IDecrit
    {
        public int id; public string t; public Leg[] legs; public int i; public double s, v; public string ph = "route"; public int air, bloque, force, gene; public long pret;   // pret : garé, attend depuis cet instant que sa manœuvre soit libre
        public double x, z, dx, dz;
        public int place = -1, box = -1, lieu = -1, quai = -1, unite = -1; public long liberer, fin; public bool sort, revient; public Trajet suite;
        public void Decrire(Flux f)
        {
            f.N("id", ref id); f.T("t", ref t); f.Legs("legs", ref legs); f.N("i", ref i); f.N("s", ref s); f.N("v", ref v); f.T("ph", ref ph); f.N("air", ref air);
            f.N("bloque", ref bloque); f.N("force", ref force); f.N("pret", ref pret); f.N("gene", ref gene); f.N("x", ref x); f.N("z", ref z); f.N("dx", ref dx); f.N("dz", ref dz);
            f.N("place", ref place); f.N("box", ref box); f.N("lieu", ref lieu); f.N("quai", ref quai); f.N("unite", ref unite); f.N("liberer", ref liberer); f.N("fin", ref fin);
            // sort : quitte la ville · revient : rentre au garage · suite : trajet du retour
            f.O("sort", ref sort); f.O("revient", ref revient); f.P("suite", ref suite, true);
            if (f.Lit) { f.O("retour", ref revient, true); f.P("retour", ref suite, true); }   // le web range les deux sous un seul nom : un oui ou un trajet
        }
    }
    public sealed class Bureau : IDecrit { public int agent, client; public void Decrire(Flux f) { f.N("agent", ref agent); f.N("client", ref client); } }
    public sealed class Autocar : IDecrit
    {
        public int id, reste, revenus; public bool arrive; public long suivant; public Trajet retour;
        public void Decrire(Flux f) { f.N("id", ref id); f.N("reste", ref reste); f.N("revenus", ref revenus); f.O("arrive", ref arrive); f.N("suivant", ref suivant); f.P("retour", ref retour); }
    }
    public sealed class Portefeuille : IDecrit
    {
        public double joyaux = Wallet.BIENVENUE, actif, jour, cadeau, horloge, teleA = 100, carA = 240;
        public string offre = ""; public double prime, montree, @base, absence, ticket, typique;
        public List<string> couleurs = new List<string> { "corail" }; public string couleur = "corail"; public bool discret;
        public void Decrire(Flux f)
        {
            f.N("joyaux", ref joyaux); f.N("actif", ref actif); f.N("jour", ref jour); f.N("cadeau", ref cadeau); f.N("horloge", ref horloge); f.N("teleA", ref teleA); f.N("carA", ref carA);
            f.T("offre", ref offre); f.N("prime", ref prime); f.N("montree", ref montree); f.N("base", ref @base); f.N("absence", ref absence); f.N("ticket", ref ticket); f.N("typique", ref typique);
            f.Textes("couleurs", couleurs); f.T("couleur", ref couleur); f.O("discret", ref discret);
        }
    }
    public sealed class Etat : IDecrit
    {
        public int schema; public string site, nom = ""; public long tic; public double pieces, gagne, vu; public int numero = 1; public uint graine = 2463534242;
        public int ventes, visites, perdus, complets, ville, quartiers = 1, objectif, parking = 1; public long parkingFin, parkingDebut;
        public double note = .5; public int equipe = 1, honoraires = 1; public long boost, prochaine = 10, passage = 90; public double[] revenus = Array.Empty<double>();
        public readonly List<EtatLieu> lieux = new List<EtatLieu>(); public readonly List<List<EtatUnite>> unites = new List<List<EtatUnite>>();
        public readonly List<Client> clients = new List<Client>(); public readonly List<Agent> agents = new List<Agent>(); public readonly List<Vehicule> vehicules = new List<Vehicule>();
        public readonly List<Bureau> bureaux = new List<Bureau>(); public readonly List<int> signatures = new List<int>(); public Autocar car; public Portefeuille portefeuille;
        public void Decrire(Flux f)
        {
            f.N("schema", ref schema); f.T("site", ref site); f.T("nom", ref nom); f.N("tic", ref tic); f.N("pieces", ref pieces); f.N("gagne", ref gagne); f.N("vu", ref vu);
            f.N("numero", ref numero); f.N("graine", ref graine); f.N("ventes", ref ventes); f.N("visites", ref visites); f.N("perdus", ref perdus); f.N("complets", ref complets);
            f.N("ville", ref ville); f.N("quartiers", ref quartiers); f.N("objectif", ref objectif); f.N("parking", ref parking); f.N("parkingFin", ref parkingFin); f.N("parkingDebut", ref parkingDebut);
            f.N("note", ref note); f.N("equipe", ref equipe); f.N("honoraires", ref honoraires); f.N("boost", ref boost); f.N("prochaine", ref prochaine); f.N("passage", ref passage);
            f.Nombres("revenus", ref revenus); f.Liste("lieux", lieux); f.Listes("unites", unites); f.Liste("clients", clients); f.Liste("agents", agents); f.Liste("vehicules", vehicules);
            f.Liste("bureaux", bureaux); f.Entiers("signatures", signatures); f.Un("car", ref car); f.Un("portefeuille", ref portefeuille);
        }
        public string Texte() => Flux.Ecrire(this);
        public static Etat Lire(string s) => Flux.Lire<Etat>(s);
    }
}
