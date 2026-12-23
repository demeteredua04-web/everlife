using System;
using Everlife.Core;
using Everlife.Geometry;

namespace Everlife.People
{
    public static partial class HairMaker
    {
        sealed partial class Builder
        {
            // ---- what hangs from or sits on the tie ----
            void TieUp(V3 T, double detail, double vol, double sx, double wave, double waveLen)
            {
                var t = st.tie; V3 sd, up, dir = Nor(T - mid); double thick = (t.r ?? 0.02) * k * (1 + vol * 0.32), ty = t.y ?? 0, tup = t.up ?? 0; Frame(dir, out sd, out up);
                if (t.kind == "lofarok" || t.kind == "copf")
                {
                    double Y = cy - ty * k - lenK * (lenK > 0 ? 0.26 : 0.6 * (ty - 0.03)) * k; int n = (int)Js.Round(22 * detail);
                    for (int i = 0; i < n; i++)
                    {
                        double a = (double)i / n * 6.28 + J0(0.2), rr = Math.Sqrt((i % 3 + 0.6) / 3), ca = Math.Cos(a), sa = Math.Sin(a); V3 d = Mad(Mad(dir, sd, ca * 0.55 * rr), up, sa * 0.5 * rr + tup), root = Mad(Mad(T, sd, ca * thick * 0.42 * rr), up, sa * thick * 0.42 * rr);
                        var g = Grow.New(Comb.Fixed, 0.006 * k + thick * 0.6 * rr); g.Down(Y + J0(0.035) * k + rr * 0.015); g.Free = true; g.Dir = sx != 0 ? Nor(d) : Nor(d.x * 0.8, (t.up ?? -0.1) + d.y * 0.2, -1); g.Grav(0, (tup != 0 ? 0.12 : 0.06) * k, 0.97); g.Wave = wave; g.WaveLen = waveLen; g.Curl = st.curl; g.End = st.end; g.Ph = st.sync ? 0 : R.Next() * 6.28; g.Face = true; g.Stiff = 1.1;
                        var P = Growing(root, g); var o = LockO.Std; o.root = 0.5; o.shade = 0.8 + rr * 0.2; o.hi = Hi(); o.bulge = 0.22; Tuft(P, thick * 0.95, o, 1.5);
                    }
                    double r = thick * 0.55; work.Clear(); for (int i = 0; i <= 14; i++) { double a = i / 14.0 * 6.28; work.Add(Mad(Mad(Mad(T, sd, Math.Cos(a) * r), up, Math.Sin(a) * r), dir, 0.006 * k)); } double w = 0.0055 * k; Tube(work, _ => w, 0.45);
                }
                else if (t.kind == "fonat")
                {
                    double Y = cy - ty * k - lenK * (lenK > 0 ? 0.26 : 0.5 * ty) * k; var g = Grow.New(Comb.Fixed, thick * 1.05); g.Down(Y); g.Dir = Nor(sx * 0.5, -0.4, sx != 0 ? 0.1 : -0.6); g.Grav(0, 0.05 * k, 0.97); g.Face = true; g.Step = 0.012; g.Stiff = 1.2; Braid(Growing(T, g), thick, false, default);
                }
                else Bun(t.kind, T, dir, sd, up, thick);
            }
            static void Frame(in V3 dir, out V3 sd, out V3 up) { sd = Nor(Crs(dir, new V3(0, 1, 0.01))); up = Crs(sd, dir); }

            // ---- buns: smooth, loose, twisted, braided, bow ----
            V3 bc, bsd, bup, bout; double brad;
            V3 On(double x, double y, double z) => Mad(Mad(Mad(bc, bsd, x * brad), bup, y * brad), bout, z * brad);
            /// <summary>One wound lock of a bun, facing away from its middle.</summary>
            void Wound(double w, double tip = 0.75, double v1 = 0.72)
            {
                var o = LockO.Std.Out(Nor(work.p[work.n >> 1] - Mad(bc, bout, -brad * 0.3))); o.bulge = 0.25; o.root = 0.75; o.tip = tip; o.v1 = v1; o.shade = 0.86 + R.Next() * 0.18; o.hi = Hi(); Lock(work, w * brad, o);
            }
            void Ball(double r, double z = 0.55, double dark = 0.42) { work.Clear(); for (int i = 0; i <= 8; i++) work.Add(On(0, 0, Lerp(-r * 0.8, r * z, i / 8.0))); double b = brad; Tube(work, s => b * r * Math.Sqrt(Math.Max(0.02, 1 - (s * 2 - 1) * (s * 2 - 1))), dark); }
            void Bun(string kind, V3 T, V3 dir, V3 sd, V3 up, double rad)
            {
                bc = Mad(T, dir, rad * (kind == "csavart" ? 0.25 : 0.62)); bsd = sd; bup = up; bout = dir; brad = rad;
                switch (kind)
                {
                    case "konty":
                        Ball(0.86); for (int i = 0; i < 20; i++) { work.Clear(); double a0 = i / 20.0 * 6.28; for (int j = 0; j <= 13; j++) { double s = j / 13.0, a = a0 + s * 2.1, la = Lerp(-0.8, 1.3, s), r = Math.Cos(la) * 1.03; work.Add(On(Math.Cos(a) * r, Math.Sin(a) * r, Math.Sin(la) * 0.87)); } Wound(0.5); }
                        break;
                    case "lazakonty":
                        Ball(0.96, 0.7, 0.68);
                        for (int i = 0; i < 30; i++)
                        {
                            V3 e, f; e.x = R.Next() - 0.5; e.y = R.Next() - 0.5; e.z = (R.Next() - 0.5) * 0.7; e = Nor(e); f.x = R.Next(); f.y = R.Next(); f.z = R.Next() + 0.2; f = Nor(Crs(e, f)); double q = 0.86 + R.Next() * 0.24, a0 = R.Next() * 6.28, n = 1.7 + R.Next() * 1.4; work.Clear();
                            for (int j = 0; j <= 12; j++) { double a = a0 + j / 12.0 * n, ca = Math.Cos(a), sa = Math.Sin(a); work.Add(On((e.x * ca + f.x * sa) * q, (e.y * ca + f.y * sa) * q, (e.z * ca + f.z * sa) * q * 0.85 + 0.05)); } Wound(0.42 + R.Next() * 0.2, 0.45, 0.95);
                        }
                        for (int i = 0; i < 9; i++) { double a = R.Next() * 6.28; work.Clear(); for (int j = 0; j <= 7; j++) { double s = j / 7.0; work.Add(On(Math.Cos(a) * (0.75 + s * 0.6), Math.Sin(a) * (0.75 + s * 0.5) - s * s * 0.5, 0.35 + s * 0.15)); } var o = LockO.Std.Out(bout); o.kind = Kind.Ritkas; o.hi = Hi(); Lock(work, rad * 0.3, o); }
                        break;
                    case "rozsa":
                        Ball(0.7, 0.5);
                        for (int q = 0; q < 5; q++) { work.Clear(); for (int j = 0; j <= 26; j++) { double s = j / 26.0, a = q * 1.257 + s * 5.2, r = Lerp(1.08, 0.12, s); work.Add(On(Math.Cos(a) * r, Math.Sin(a) * r, 0.1 + 0.62 * Smooth(0, 1, s) + 0.05 * Math.Sin(q * 2))); } var o = LockO.Std; o.bulge = 0.35; o.root = 0.8; o.v1 = 0.8; o.shade = 0.8 + 0.07 * q; o.hi = Hi(); Lock(work, rad * 0.55, o); }
                        break;
                    case "csavart":
                        Ball(0.78, 0.4);
                        for (int i = 0; i < 16; i++) { double s0 = i % 2 != 0 ? 1 : -1, y = Lerp(0.75, -0.85, i / 15.0); work.Clear(); for (int j = 0; j <= 12; j++) { double s = j / 12.0, a = Lerp(-1.25, 1.25, s); work.Add(On(s0 * Math.Sin(a) * 1.25, y * Math.Cos(a * 0.9) + s0 * Math.Sin(a) * 0.3 - 0.12 * Math.Cos(a), Math.Cos(a) * (0.86 + 0.05 * (i % 3)))); } Wound(0.5, 0.6); }
                        break;
                    case "fonottkonty":
                        Ball(0.62, 0.5);
                        a.Clear(); for (int j = 0; j <= 44; j++) { double s = j / 44.0, t = 1.6 + s * 6.9, r = Lerp(0.72, 0.6, s); a.Add(On(Math.Cos(t) * r, Math.Sin(t) * r, 0.12 + s * 0.2)); } Braid(a, rad * 0.4, true, dir);
                        a.Clear(); for (int j = 0; j <= 18; j++) { double t = j / 18.0 * 5.6; a.Add(On(Math.Cos(t) * 0.24, Math.Sin(t) * 0.24, 0.45)); } Braid(a, rad * 0.26, true, dir);
                        break;
                    case "masni":
                        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 6; i++)
                            {
                                double q = 0.72 + i * 0.075; work.Clear(); for (int j = 0; j <= 16; j++) { double t = j / 16.0, sn = Math.Sin(t * Math.PI); work.Add(On(s * Math.Pow(sn, 0.8) * 1.75 * q, Math.Sin(t * Math.PI * 2) * 0.62 * q + 0.1, 0.05 + 0.28 * sn + (i - 3) * 0.045)); }
                                var o = LockO.Std.Out(Nor(Mad(dir, up, 0.5))); o.tip = 0.8; o.root = 0.7; o.v1 = 0.7; o.shade = 0.84 + i * 0.03; o.hi = Hi(); Lock(work, rad * 0.62, o);
                            }
                        for (int i = 0; i < 5; i++) { work.Clear(); for (int j = 0; j <= 8; j++) { double t = Lerp(-2, 2, j / 8.0); work.Add(On((i - 2) * 0.09, Math.Sin(t) * 0.42 + 0.08, Math.Cos(t) * 0.4 + 0.12)); } var o = LockO.Std.Out(dir); o.bulge = 0.3; o.tip = 1; o.root = 1; o.v1 = 0.6; o.shade = 0.95; Lock(work, rad * 0.26, o); }
                        break;
                }
            }

            /// <summary>Three strands plaited along a path; fixedOut: lies flat on a bun (no loose end), otherwise on the body.</summary>
            void Braid(Path path, double r, bool fixedOut, V3 dir)
            {
                int n = path.n; var p = path.p; double L = 0; if (len.Length < n) len = new double[n * 2]; len[0] = 0; for (int i = 1; i < n; i++) len[i] = L += Dist(p[i], p[i - 1]); if (L < 0.04) return; int pts = (int)Js.Round(L / 0.0052); double freq = L / (r * 5.2) * Math.PI * 2;
                for (int q = 0; q < 3; q++)
                {
                    work.Clear(); int h0 = 0, h1 = 0, h2 = 0; for (int i = 0; i <= pts; i++)
                    {
                        double s = (double)i / pts, a = s * freq + q * Math.PI * 2 / 3, rr = r * Lerp(1, 0.55, s); V3 c = Along(p, n, s * L, ref h0), t = Nor(Along(p, n, Math.Min(1, s + 0.02) * L, ref h1) - Along(p, n, Math.Max(0, s - 0.02) * L, ref h2)), o; if (fixedOut) o = dir; else M.Out(c, out o); o = Across(o, t);
                        work.Add(Mad(Mad(c, Crs(t, o), Math.Sin(a) * rr * 0.72), o, Math.Sin(a * 2) * rr * 0.34));
                    }
                    if (real) RealTube(work, s => r * Lerp(0.66, 0.38, s) * (s > 0.96 ? 0.6 : 1) * (1 + 0.14 * Math.Sin(2 * (s * freq + q * Math.PI * 2 / 3))), 0.9, melir && q == 1, null, fixedOut ? 1 : 0.86, L / k * 26, 0.12); else Tube(work, s => r * Lerp(0.62, 0.36, s) * (s > 0.96 ? 0.6 : 1), 0.76 + q * 0.05, melir && q == 1);
                }
                if (fixedOut) return; V3 e = p[n - 1], d = Nor(e - p[n - 2]); for (int i = 0; i < 7; i++) { double a = i / 7.0 * 6.28; work.Clear(); for (int j = 0; j < 6; j++) work.Add(new V3(e.x + d.x * j * 0.011 + Math.Cos(a) * r * 0.35 * (1 + j * 0.13), e.y - j * 0.011, e.z + d.z * j * 0.011 + Math.Sin(a) * r * 0.35 * (1 + j * 0.13))); var o = LockO.Std; o.tip = 0.15; o.bulge = 0.3; Lock(work, r * 0.8, o); }
            }
            /// <summary>Point at distance d along the path; from: where the last search ended (d only grows).</summary>
            V3 Along(V3[] p, int n, double d, ref int from) { int i = from; while (i < n - 2 && len[i + 1] < d) i++; from = i; return V3.Lerp(p[i], p[i + 1], Js.Clamp((d - len[i]) / Math.Max(1e-5, len[i + 1] - len[i]))); }

            // ---- in front ----
            /// <summary>Locks that fall in front and frame the face, on one side. y: how far down from the middle of the head, end: how much the tip bends out.</summary>
            void Framing(double y, double end, int n, double w, double lift, double px, double lenK, int s, double wave = 0, double waveLen = 0)
            {
                for (int i = 0; i < n; i++)
                {
                    double u = n == 1 ? 0.4 : (double)i / (n - 1), az = Math.Asin(Js.Clamp(px / (0.09 * k), -0.6, 0.6)) + s * Lerp(0.04, 0.5, u); V3 root = M.At(M.Hairline(az) * Lerp(0.9, 0.97, u), az, 0.001);
                    var g = Grow.New(Comb.Frame, lift * 0.8 + 0.005 * k); g.Down(cy - (y * Lerp(0.72, 1.12, u) + lenK * 0.05 + (R.Next() - 0.5) * 0.02) * k); g.Face = true; g.Step = 0.011; g.Stiff = 1; g.Lift = 0.006 * k; g.A = s; g.B = Lerp(0.05, 0.071, u) * k; g.Grav(0.02 * k, 0.11 * k, 0.55); g.End = end; g.Ph = s + i * 0.4; g.Wave = wave; g.WaveLen = waveLen; if (real && wave == 0) { g.Curl = st.curl; if (st.wave != null) { g.Wave = st.wave[0] * 0.8; g.WaveLen = st.wave[1]; } } // in front as everywhere else
                    var P = Growing(root, g); bool thin = w < 0.016; var o = LockO.Std; o.kind = thin ? Kind.Kozepes : Kind.Tomott; o.tip = 0.35; o.root = 0.6; o.hi = Hi(); Lock(P, w * k * (thin ? 1.5 : 1), o);
                    for (int j = 0; j < P.n; j++) { P.p[j].x += s * 0.004 * k * (R.Next() - 0.3); P.p[j].z += 0.002 * k; } o = LockO.Std; o.kind = Kind.Ritkas; o.hi = Hi(); Lock(P, w * k, o);
                }
            }
            Grow Front(Comb c) { var g = Grow.New(c, O * 0.9 + 0.0035 * k); g.Grav(0.01 * k, 0.05 * k, 0.85); g.Face = true; g.Step = 0.0095; g.Stiff = 0.7; return g; }
            Grow Combed(double x, double y, double z) { var g = Front(Comb.Fixed); g.Dir = Nor(x, y, z); return g; }
            void Put(double az, double u, in Grow g, double w, double tip = 0.3, double bulge = 0.2)
            {
                var P = Growing(M.At(M.Hairline(az) * u, az, 0.0006), g); var o = LockO.Std; o.tip = Math.Max(tip, 0.4); o.bulge = bulge; o.hi = Hi(); o.shade = 0.94 + R.Next() * 0.1; Lock(P, w * k, o); if (!(R.Next() < 0.7)) return;
                for (int i = 0; i < P.n; i++) { P.p[i].x += (R.Next() - 0.5) * 0.002 * k; P.p[i].z += 0.0018 * k; } o.kind = R.Next() < 0.5 ? Kind.Kozepes : Kind.Ritkas; Lock(P, w * k * 1.1, o);
            }
            /// <summary>Fringe and stray locks, chosen separately from the hairdo.</summary>
            void Bangs(Hair h)
            {
                double brow = cy + 0.004 * k, fl = h.bangLen ?? 0, tl = h.strandLen ?? 0, part = st.part * 0.045 * k; string b = h.bangs ?? "nincs", t = h.strands ?? "nincs";
                if (b == "egyenes" || b == "tepett" || b == "rovidfrufru")
                {
                    bool torn = b == "tepett"; int n = torn ? 11 : 15; for (int r = 0; r < 3; r++) for (int i = 0; i < n; i++) { double x = (i + 0.5 + r % 2 * 0.5) / n * 2 - 1, y = brow + (b == "rovidfrufru" ? 0.026 : 0.004) * k - fl * 0.022 * k - x * x * 0.012 * k + (torn ? (R.Next() - 0.35) * 0.018 * k : 0); var g = Combed(x * 0.55, 0, 1); g.Down(y); Put(x * 0.72, 0.74 - r * 0.13, g, torn ? 0.021 : 0.019, torn ? 0.12 : 0.62); }
                }
                else if (b == "oldalra" || b == "hosszuoldalra")
                {
                    int s = st.part >= 0 ? -1 : 1; for (int r = 0; r < 3; r++) for (int i = 0; i < 12; i++) { double u = i / 11.0; var g = Front(Comb.SideBang); g.A = s; g.Long((Lerp(b == "hosszuoldalra" ? 0.16 : 0.115, 0.055, u) + fl * 0.03) * k); g.Grav(0.03 * k, 0.13 * k, 0.6); Put(-s * Lerp(0.5, -0.62, u), 0.78 - r * 0.13, g, 0.02, 0.15); }
                }
                else if (b == "fuggony")
                {
                    for (int s = -1; s <= 1; s += 2) for (int r = 0; r < 3; r++) for (int i = 0; i < 6; i++) { double u = i / 5.0; var g = Front(Comb.Curtain); g.A = s; g.B = brow; g.Down(brow - Lerp(0.028, 0.06, u) * k - fl * 0.03 * k); g.Grav(0.015 * k, 0.08 * k, 0.6); g.End = 0.008; Put(s * Lerp(0.05, 0.6, u), 0.84 - r * 0.14, g, 0.02, 0.15); }
                }
                else if (b == "arcba") for (int s = -1; s <= 1; s += 2) Framing(0.1 + fl * 0.05, 0.022, 7, 0.024, O, part, 0, s);
                else if (b == "gondor") for (int r = 0; r < 3; r++) for (int i = 0; i < 17; i++) { double x = (i + 0.5 + r % 2 * 0.5) / 17 * 2 - 1; var g = Combed(x * 0.6, 0, 1); g.Down(brow + (0.012 - fl * 0.02 - x * x * 0.02 + (R.Next() - 0.5) * 0.014) * k); g.Curl = 0.0062; g.Ph = R.Next() * 6; Put(x * 0.8, 0.86 - r * 0.15, g, 0.015, 0.5, 0.35); }
                // stray locks start at the edge of the forehead and fall in front of the face, by the cheekbone
                if (t == "ketoldalt" || t == "egyoldalt") for (int s = t == "egyoldalt" ? 1 : -1; s <= 1; s += 2) Framing(0.14 + tl * 0.07, 0.012, 2, 0.013, O * 0.6, part, 0, s);
                else if (t == "hullamos") for (int s = -1; s <= 1; s += 2) Framing(0.15 + tl * 0.07, 0, 3, 0.012, O * 0.6, part, 0, s, 0.008, 0.07);
                else if (t == "homlokba") for (int i = 0; i < 6; i++) { double x = Brow[i]; var g = Combed(x * 0.7 + Math.Sin(i * 2.1) * 0.35, 0.1, 1); g.Down(brow - (0.004 + i % 3 * 0.013 + tl * 0.03) * k); g.Wave = 0.003; g.WaveLen = 0.06; g.Ph = i * 1.3; g.Off = O + 0.007 * k; Put(x, 0.9, g, 0.0085, 0.3); }
                else if (t == "fulnel") for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 2; i++) { var g = Front(Comb.Loose); g.A = s * 1.1; g.Down(cy - (0.085 + tl * 0.07) * k); g.Off = O + 0.006 * k; g.Step = 0.012; g.Grav(0.01 * k, 0.07 * k, 0.9); g.Curl = 0.0045; Put(s * (1.18 + i * 0.09), 0.97, g, 0.008, 0.4, 0.3); }
                else if (t == "tarkonal") for (int i = 0; i < 9; i++) { var g = Front(Comb.Fixed); g.Dir = new V3(0, -1, -0.2); g.Down(cy - (0.13 + R.Next() * 0.03 + tl * 0.07) * k); g.Wave = 0.004; g.WaveLen = 0.05; g.Ph = i; Put(Math.PI + (i / 8.0 * 2 - 1) * 0.75, 0.96, g, 0.009, 0.1); }
            }
            static readonly double[] Brow = { -0.42, -0.2, -0.05, 0.12, 0.3, 0.5 };

            public MeshData Moustache(BodyShape S, float[] Q, string color, HeadMap map)
            {
                Begin(map, S, false); if (Real) StartReal(1); V3 col = Lin(color); c1 = new V3(col.x * 0.8, col.y * 0.78, col.z * 0.76); R = new Rand(11); melir = false; const int n = 11; double x1 = 0; for (int i = 0; i < Q.Length; i += 3) x1 = Math.Max(x1, Math.Abs(Q[i] - mid.x));
                double[] top = new double[n + 1], bot = new double[n + 1], z = new double[n + 1]; for (int i = 0; i <= n; i++) { top[i] = z[i] = -9; bot[i] = 9; }
                for (int i = 0; i < Q.Length; i += 3) { int j = (int)Math.Min(n, Js.Round(Math.Abs(Q[i] - mid.x) / x1 * n)); top[j] = Math.Max(top[j], Q[i + 1]); bot[j] = Math.Min(bot[j], Q[i + 1]); z[j] = Math.Max(z[j], Q[i + 2]); }
                double At(double[] a, double u) { double f = Js.Clamp(u) * n; int i = Math.Min(n - 1, (int)f); return Lerp(a[i], a[i + 1], f - i); }
                for (int r = 0; r < 2; r++) for (int s = -1; s <= 1; s += 2) for (int i = 0; i < n; i++)
                        {
                            double u = (i + 0.35 + r * 0.4) / n, at = At(top, u * 0.8), H = at - At(bot, u * 0.8), az = At(z, u * 0.8); work.Clear();
                            for (int j = 0; j <= 6; j++) { double v = j / 6.0, w = Math.Min(1.02, u * 0.8 + v * (0.1 + u * 0.2)); work.Add(new V3(mid.x + s * w * x1, at - H * (0.1 + 0.12 * r) - v * H * (0.52 + 0.14 * r) - u * u * v * 0.003 * k, Math.Min(az, At(z, w)) - 0.0035 * k + Math.Sin(v * Math.PI) * 0.0016 * k + r * -0.0006)); }
                            var o = LockO.Std.Out(Nor(s * u * 0.7, 0.15, 1)); o.tip = 0.25; o.root = 0.6; o.bulge = 0.28; R.Next(); o.shade = 0.92 + R.Next() * 0.12; Lock(work, 0.0066 * k * (1 - u * 0.25), o);
                        }
                var m = real ? FinishReal() : Finish(); M = null; return m;
            }
        }
    }
}
