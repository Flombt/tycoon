using System;
using System.Collections.Generic;
using UnityEngine;

namespace MobileTycoon.Park.Qualite
{
    /// <summary>
    /// Recherche un croisement transversal entre deux surfaces triangulées,
    /// en coordonnées monde. Le résultat ne mesure pas une profondeur.
    /// </summary>
    public sealed class ContactMaillage
    {
        const float Tolerance = 0.0001f; // 0,1 mm en mètres Unity
        readonly Triangle[] batiment;
        readonly List<Triangle> proches = new List<Triangle>();

        readonly struct Triangle
        {
            public readonly Vector3 A, B, C;
            public readonly Vector3 Min, Max, Normale;

            public Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                A = a;
                B = b;
                C = c;
                Min = Vector3.Min(a, Vector3.Min(b, c));
                Max = Vector3.Max(a, Vector3.Max(b, c));
                Vector3 n = Vector3.Cross(b - a, c - a);
                float longueur = n.magnitude;
                Normale = longueur > 1e-8f ? n / longueur : Vector3.zero;
            }
        }

        public ContactMaillage(Mesh mesh, Matrix4x4 world)
        {
            if (mesh == null)
                throw new ArgumentNullException(nameof(mesh));

            Vector3[] sommets = mesh.vertices;
            for (int i = 0; i < sommets.Length; i++)
                sommets[i] = world.MultiplyPoint3x4(sommets[i]);

            int[] indices = mesh.triangles;
            var valides = new List<Triangle>(indices.Length / 3);
            for (int i = 0; i < indices.Length; i += 3)
            {
                var t = new Triangle(sommets[indices[i]], sommets[indices[i + 1]], sommets[indices[i + 2]]);
                if (t.Normale.sqrMagnitude > 0)
                    valides.Add(t);
            }
            batiment = valides.ToArray();
        }

        /// <summary>
        /// Le témoin doit être au-dessus du seuil donné. Les triangles
        /// coplanaires et les simples tangences ne sont pas comptés.
        /// </summary>
        public bool Chercher(Vector3[] sommetsVisiteurMonde, int[] trianglesVisiteur,
                             float hauteurMinMonde, out Vector3 position)
        {
            if (sommetsVisiteurMonde == null)
                throw new ArgumentNullException(nameof(sommetsVisiteurMonde));
            if (trianglesVisiteur == null)
                throw new ArgumentNullException(nameof(trianglesVisiteur));
            if (trianglesVisiteur.Length % 3 != 0)
                throw new ArgumentException("Indices de triangles incomplets.", nameof(trianglesVisiteur));

            position = default;
            if (sommetsVisiteurMonde.Length == 0 || trianglesVisiteur.Length == 0)
                return false;

            float niveau = hauteurMinMonde + Tolerance;
            Vector3 min = sommetsVisiteurMonde[0];
            Vector3 max = min;
            foreach (Vector3 sommet in sommetsVisiteurMonde)
            {
                min = Vector3.Min(min, sommet);
                max = Vector3.Max(max, sommet);
            }
            if (max.y <= niveau)
                return false;
            min.y = Mathf.Max(min.y, niveau);

            proches.Clear();
            foreach (Triangle mur in batiment)
                if (CroiseBornes(min, max, mur.Min, mur.Max))
                    proches.Add(mur);

            if (proches.Count == 0)
                return false;

            for (int i = 0; i < trianglesVisiteur.Length; i += 3)
            {
                Vector3 a = sommetsVisiteurMonde[trianglesVisiteur[i]];
                Vector3 b = sommetsVisiteurMonde[trianglesVisiteur[i + 1]];
                Vector3 c = sommetsVisiteurMonde[trianglesVisiteur[i + 2]];
                if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) <= niveau)
                    continue;

                var corps = new Triangle(a, b, c);
                if (corps.Normale.sqrMagnitude == 0)
                    continue;

                var minCorps = corps.Min;
                minCorps.y = Mathf.Max(minCorps.y, niveau);
                foreach (Triangle mur in proches)
                    if (CroiseBornes(minCorps, corps.Max, mur.Min, mur.Max)
                        && Intersection(corps, mur, niveau, out position))
                        return true;
            }
            return false;
        }

        static bool CroiseBornes(Vector3 minA, Vector3 maxA, Vector3 minB, Vector3 maxB)
        {
            return minA.x <= maxB.x && minB.x <= maxA.x
                && minA.y <= maxB.y && minB.y <= maxA.y
                && minA.z <= maxB.z && minB.z <= maxA.z;
        }

        static Vector3 Coupe(Vector3 a, Vector3 b, float da, float db)
        {
            return a + (b - a) * (da / (da - db));
        }

        static bool Section(in Triangle t, in Triangle plan, out Vector3 a, out Vector3 b)
        {
            float da = Vector3.Dot(plan.Normale, t.A - plan.A);
            float db = Vector3.Dot(plan.Normale, t.B - plan.A);
            float dc = Vector3.Dot(plan.Normale, t.C - plan.A);
            a = b = default;
            if (Mathf.Min(da, Mathf.Min(db, dc)) >= -Tolerance
                || Mathf.Max(da, Mathf.Max(db, dc)) <= Tolerance)
                return false;

            // Une coupe franche isole un sommet d'un côté du plan.
            if ((da < 0) == (db < 0))
            {
                a = Coupe(t.C, t.A, dc, da);
                b = Coupe(t.C, t.B, dc, db);
            }
            else if ((db < 0) == (dc < 0))
            {
                a = Coupe(t.A, t.B, da, db);
                b = Coupe(t.A, t.C, da, dc);
            }
            else
            {
                a = Coupe(t.B, t.C, db, dc);
                b = Coupe(t.B, t.A, db, da);
            }
            return true;
        }

        static bool Intersection(in Triangle corps, in Triangle mur, float niveau, out Vector3 position)
        {
            position = default;
            if (!Section(corps, mur, out Vector3 a, out Vector3 b)
                || !Section(mur, corps, out Vector3 c, out Vector3 d))
                return false;

            // Les deux coupes suivent la même droite. Comparer les intervalles
            // sur le segment du visiteur en coordonnées relatives à a.
            Vector3 delta = b - a;
            float longueur = delta.magnitude;
            if (longueur <= Tolerance)
                return false;
            Vector3 axe = delta / longueur;
            float sc = Vector3.Dot(c - a, axe);
            float sd = Vector3.Dot(d - a, axe);
            float debut = Mathf.Max(0, Mathf.Min(sc, sd));
            float fin = Mathf.Min(longueur, Mathf.Max(sc, sd));
            if (fin - debut <= Tolerance)
                return false;

            float pente = axe.y;
            float yDebut = a.y + pente * debut;
            float yFin = a.y + pente * fin;
            if (Mathf.Max(yDebut, yFin) <= niveau)
                return false;
            if (yDebut < niveau)
                debut = (niveau - a.y) / pente;
            if (yFin < niveau)
                fin = (niveau - a.y) / pente;
            if (fin - debut <= Tolerance)
                return false;

            position = a + axe * ((debut + fin) * .5f);
            return true;
        }
    }
}
