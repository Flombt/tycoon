        // Le banc d'essai magnétique porte la maquette entière. Le plateau et les
        // colonnes reviennent ensemble à zéro, même en cas de recharge en vol.
        Mesh plasma;
        Transform field;
        Transform FlightField(Transform parent)
        {
            if (!plasma)
            {
                const int N = 10;
                var vertices = new List<Vector3>();
                var uv = new List<Vector2>();
                var tris = new List<int>();
                for (int p = 0; p < 6; p++)
                {
                    float a = p * Mathf.PI / 3;
                    var axis = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.95f;
                    for (int j = 0; j < N; j++)
                    {
                        float b = 2 * Mathf.PI * j / N;
                        var radial = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                        int t = vertices.Count, u = 2 * (p*N + (j+1)%N);
                        vertices.Add(axis + radial * .29f);
                        vertices.Add(axis + Vector3.up + radial * .14f);
                        var tint = p%2 == 0 ? new Vector2(4.5f/16, 1 - .5f/8) : new Vector2(7.5f/16, 1 - 1.5f/8);
                        uv.Add(tint); uv.Add(tint);
                        tris.Add(t); tris.Add(t+1); tris.Add(u);
                        tris.Add(u); tris.Add(t+1); tris.Add(u+1);
                    }
                }
                plasma = new Mesh { name = "Champ Aster" };
                plasma.SetVertices(vertices);
                plasma.SetUVs(0, uv);
                plasma.SetTriangles(tris, 0);
                plasma.RecalculateNormals();
                meshes.Add(plasma);
            }
            var r = Part(parent, plasma, catalog.palette, "Bobines du banc");
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r.transform;
        }

        void Launch(Transform platform, Vector3 socket, float cycle, int level, bool reduced)
        {
            var parent = platform.parent;
            if (!field || field.parent != parent) field = FlightField(parent);
            // Fondu en cosinus avec vitesse nulle au contact et au sommet.
            float t = Mathf.Clamp01((cycle - .13f) / .77f);
            float lift = reduced ? 0 : .92f * (1 - Mathf.Cos(2*Mathf.PI*t));
            platform.localPosition = socket + Vector3.up * lift;
            field.localPosition = socket + Vector3.up * (.15f + .32f * level);
            field.localScale = new Vector3(1, lift, 1);
            if (field.gameObject.activeSelf != (lift > .001f)) field.gameObject.SetActive(lift > .001f);
        }

        // Marquage au sol du cadran, sans collider et sans ombre.
        Mesh dial;
        void PaintDial(Transform anchor)
        {
            if (!dial)
            {
                var pos = new List<Vector3>();
                var uv = new List<Vector2>();
                var tris = new List<int>();
                void Arc(float start, float end, float a, float b, int color)
                {
                    int i = pos.Count;
                    void Point(float theta, float radius)
                    {
                        pos.Add(new Vector3(radius * Mathf.Cos(theta), .024f, radius * Mathf.Sin(theta) + .32f));
                        uv.Add(new Vector2((color + .5f) / 16, 1 - .5f / 8));
                    }
                    Point(start,a); Point(end,a); Point(end,b); Point(start,b);
                    tris.Add(i); tris.Add(i+1); tris.Add(i+2);
                    tris.Add(i+2); tris.Add(i+3); tris.Add(i);
                }
                for (int j=0; j<120; j++)
                {
                    float t = Mathf.PI * j / 60, step = Mathf.PI / 60;
                    if (j%10 < 9) Arc(t, t+step, 5.79f, 6.01f, j%30 < 9 ? 6 : 4);
                    if (j%5 == 0) Arc(t, t+.032f, 6.10f, j%10 == 0 ? 6.56f : 6.32f, 5);
                }
                dial = new Mesh { name = "Cadran des cadets" };
                dial.SetVertices(pos);
                dial.SetUVs(0, uv);
                dial.SetTriangles(tris, 0);
                dial.RecalculateNormals();
                meshes.Add(dial);
            }
            var paint = Part(anchor, dial, catalog.palette, "Cadran");
            paint.shadowCastingMode = ShadowCastingMode.Off;
        }
