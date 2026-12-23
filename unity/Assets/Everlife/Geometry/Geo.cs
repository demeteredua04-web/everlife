using System;
using System.Collections.Generic;

namespace Everlife.Geometry
{
    // Engine-free 3D maths and mesh data. Conventions are those of the browser game (three.js):
    // right-handed, y up, counter-clockwise triangles, metres. Only the Unity adapter converts to Unity's space.

    public struct V3
    {
        public double x, y, z; public V3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
        public static readonly V3 Zero = new V3(0, 0, 0), One = new V3(1, 1, 1), Up = new V3(0, 1, 0);
        public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z); public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z); public static V3 operator -(V3 a) => new V3(-a.x, -a.y, -a.z);
        public static V3 operator *(V3 a, double k) => new V3(a.x * k, a.y * k, a.z * k); public static V3 operator *(double k, V3 a) => a * k; public static V3 operator /(V3 a, double k) => new V3(a.x / k, a.y / k, a.z / k);
        public double Dot(V3 b) => x * b.x + y * b.y + z * b.z; public V3 Cross(V3 b) => new V3(y * b.z - z * b.y, z * b.x - x * b.z, x * b.y - y * b.x);
        public double LengthSq => x * x + y * y + z * z; public double Length => Math.Sqrt(LengthSq);
        /// <summary>Like three.js: a zero vector stays zero.</summary>
        public V3 Normalized { get { double l = Length; return l == 0 ? this : this / l; } }
        public static V3 Lerp(V3 a, V3 b, double t) => new V3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        public double this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public override string ToString() => $"({x:0.####}, {y:0.####}, {z:0.####})";
    }

    public struct Quat
    {
        public double x, y, z, w; public Quat(double x, double y, double z, double w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static readonly Quat Identity = new Quat(0, 0, 0, 1);
        /// <summary>three.js Euler with its default order, XYZ (radians).</summary>
        public static Quat Euler(double x, double y, double z)
        {
            double c1 = Math.Cos(x / 2), c2 = Math.Cos(y / 2), c3 = Math.Cos(z / 2), s1 = Math.Sin(x / 2), s2 = Math.Sin(y / 2), s3 = Math.Sin(z / 2);
            return new Quat(s1 * c2 * c3 + c1 * s2 * s3, c1 * s2 * c3 - s1 * c2 * s3, c1 * c2 * s3 + s1 * s2 * c3, c1 * c2 * c3 - s1 * s2 * s3);
        }
        public static Quat Axis(V3 a, double angle) { double s = Math.Sin(angle / 2); return new Quat(a.x * s, a.y * s, a.z * s, Math.Cos(angle / 2)); }
        /// <summary>three.js setFromUnitVectors.</summary>
        public static Quat Between(V3 a, V3 b)
        {
            double r = a.Dot(b) + 1; Quat q;
            if (r < 1e-8) { r = 0; q = Math.Abs(a.x) > Math.Abs(a.z) ? new Quat(-a.y, a.x, 0, r) : new Quat(0, -a.z, a.y, r); } else { var c = a.Cross(b); q = new Quat(c.x, c.y, c.z, r); }
            return q.Normalized;
        }
        /// <summary>a * b: first b, then a.</summary>
        public static Quat operator *(Quat a, Quat b) => new Quat(a.x * b.w + a.w * b.x + a.y * b.z - a.z * b.y, a.y * b.w + a.w * b.y + a.z * b.x - a.x * b.z, a.z * b.w + a.w * b.z + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public Quat Inverse => new Quat(-x, -y, -z, w);
        public double Dot(Quat b) => x * b.x + y * b.y + z * b.z + w * b.w;
        public Quat Normalized { get { double l = Math.Sqrt(Dot(this)); return l == 0 ? Identity : new Quat(x / l, y / l, z / l, w / l); } }
        public V3 Rotate(V3 v) { double tx = 2 * (y * v.z - z * v.y), ty = 2 * (z * v.x - x * v.z), tz = 2 * (x * v.y - y * v.x); return new V3(v.x + w * tx + y * tz - z * ty, v.y + w * ty + z * tx - x * tz, v.z + w * tz + x * ty - y * tx); }
        /// <summary>three.js slerp.</summary>
        public static Quat Slerp(Quat a, Quat b, double t)
        {
            if (t <= 0) return a; if (t >= 1) return b; double c = a.Dot(b); if (c < 0) { b = new Quat(-b.x, -b.y, -b.z, -b.w); c = -c; } if (c >= 1) return a;
            double s2 = 1 - c * c; if (s2 <= double.Epsilon) { double s = 1 - t; return new Quat(s * a.x + t * b.x, s * a.y + t * b.y, s * a.z + t * b.z, s * a.w + t * b.w).Normalized; }
            double sn = Math.Sqrt(s2), h = Math.Atan2(sn, c), ra = Math.Sin((1 - t) * h) / sn, rb = Math.Sin(t * h) / sn; return new Quat(a.x * ra + b.x * rb, a.y * ra + b.y * rb, a.z * ra + b.z * rb, a.w * ra + b.w * rb);
        }
    }

    /// <summary>Affine transform: rows of a 3x4 matrix, column vectors.</summary>
    public struct M4
    {
        public double m00, m01, m02, m03, m10, m11, m12, m13, m20, m21, m22, m23;
        public static readonly M4 Identity = new M4 { m00 = 1, m11 = 1, m22 = 1 };
        public static M4 Compose(V3 p, Quat q, V3 s)
        {
            double x2 = q.x + q.x, y2 = q.y + q.y, z2 = q.z + q.z, xx = q.x * x2, xy = q.x * y2, xz = q.x * z2, yy = q.y * y2, yz = q.y * z2, zz = q.z * z2, wx = q.w * x2, wy = q.w * y2, wz = q.w * z2;
            return new M4 { m00 = (1 - (yy + zz)) * s.x, m10 = (xy + wz) * s.x, m20 = (xz - wy) * s.x, m01 = (xy - wz) * s.y, m11 = (1 - (xx + zz)) * s.y, m21 = (yz + wx) * s.y, m02 = (xz + wy) * s.z, m12 = (yz - wx) * s.z, m22 = (1 - (xx + yy)) * s.z, m03 = p.x, m13 = p.y, m23 = p.z };
        }
        /// <summary>a * b: first b, then a.</summary>
        public static M4 operator *(M4 a, M4 b) => new M4
        {
            m00 = a.m00 * b.m00 + a.m01 * b.m10 + a.m02 * b.m20, m01 = a.m00 * b.m01 + a.m01 * b.m11 + a.m02 * b.m21, m02 = a.m00 * b.m02 + a.m01 * b.m12 + a.m02 * b.m22, m03 = a.m00 * b.m03 + a.m01 * b.m13 + a.m02 * b.m23 + a.m03,
            m10 = a.m10 * b.m00 + a.m11 * b.m10 + a.m12 * b.m20, m11 = a.m10 * b.m01 + a.m11 * b.m11 + a.m12 * b.m21, m12 = a.m10 * b.m02 + a.m11 * b.m12 + a.m12 * b.m22, m13 = a.m10 * b.m03 + a.m11 * b.m13 + a.m12 * b.m23 + a.m13,
            m20 = a.m20 * b.m00 + a.m21 * b.m10 + a.m22 * b.m20, m21 = a.m20 * b.m01 + a.m21 * b.m11 + a.m22 * b.m21, m22 = a.m20 * b.m02 + a.m21 * b.m12 + a.m22 * b.m22, m23 = a.m20 * b.m03 + a.m21 * b.m13 + a.m22 * b.m23 + a.m23
        };
        public V3 Point(V3 v) => new V3(m00 * v.x + m01 * v.y + m02 * v.z + m03, m10 * v.x + m11 * v.y + m12 * v.z + m13, m20 * v.x + m21 * v.y + m22 * v.z + m23);
        public V3 Direction(V3 v) => new V3(m00 * v.x + m01 * v.y + m02 * v.z, m10 * v.x + m11 * v.y + m12 * v.z, m20 * v.x + m21 * v.y + m22 * v.z);
        public double Determinant => m00 * (m11 * m22 - m12 * m21) - m01 * (m10 * m22 - m12 * m20) + m02 * (m10 * m21 - m11 * m20);
        /// <summary>Transforms a surface normal (inverse transpose, normalised), as three.js applyMatrix4 does.</summary>
        public V3 Normal(V3 n)
        {
            double k = Determinant < 0 ? -1 : 1;
            return (new V3((m11 * m22 - m12 * m21) * n.x + (m12 * m20 - m10 * m22) * n.y + (m10 * m21 - m11 * m20) * n.z, (m02 * m21 - m01 * m22) * n.x + (m00 * m22 - m02 * m20) * n.y + (m01 * m20 - m00 * m21) * n.z, (m01 * m12 - m02 * m11) * n.x + (m02 * m10 - m00 * m12) * n.y + (m00 * m11 - m01 * m10) * n.z) * k).Normalized;
        }
    }

    /// <summary>A mesh as plain numbers. Normals and UVs may be missing; extra per-vertex data (tints, cuts, skin weights) goes into Extra.</summary>
    public sealed class MeshData
    {
        public sealed class Attr { public float[] data; public int size; public Attr(float[] d, int s) { data = d; size = s; } }
        public float[] P = new float[0], N, UV; public int[] I; public Dictionary<string, Attr> Extra;
        /// <summary>Material: a kind plus colour or texture name; the adapter turns it into a real Unity material.</summary>
        public string Material;
        public int VertexCount => P.Length / 3; public int TriangleCount => (I != null ? I.Length : P.Length / 3) / 3;
        public V3 Pos(int i) => new V3(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]); public V3 Nor(int i) => new V3(N[i * 3], N[i * 3 + 1], N[i * 3 + 2]);
        public void Set(string name, float[] d, int size) { (Extra ?? (Extra = new Dictionary<string, Attr>()))[name] = new Attr(d, size); }
        public float[] Get(string name) => Extra != null && Extra.TryGetValue(name, out var a) ? a.data : null;
        public MeshData Clone()
        {
            var m = new MeshData { P = (float[])P.Clone(), N = (float[])N?.Clone(), UV = (float[])UV?.Clone(), I = (int[])I?.Clone(), Material = Material }; if (Extra != null) foreach (var e in Extra) m.Set(e.Key, (float[])e.Value.data.Clone(), e.Value.size); return m;
        }
        /// <summary>Changes this mesh in place and returns it. Winding is kept, as in three.js.</summary>
        public MeshData Apply(M4 m)
        {
            for (int i = 0; i < P.Length; i += 3) { var v = m.Point(new V3(P[i], P[i + 1], P[i + 2])); P[i] = (float)v.x; P[i + 1] = (float)v.y; P[i + 2] = (float)v.z; }
            if (N != null) for (int i = 0; i < N.Length; i += 3) { var v = m.Normal(new V3(N[i], N[i + 1], N[i + 2])); N[i] = (float)v.x; N[i + 1] = (float)v.y; N[i + 2] = (float)v.z; } return this;
        }
        public MeshData Translate(double x, double y, double z) => Apply(M4.Compose(new V3(x, y, z), Quat.Identity, V3.One));
        public MeshData Rotate(double x, double y, double z) => Apply(M4.Compose(V3.Zero, Quat.Euler(x, y, z), V3.One));
        public MeshData Scale(double x, double y, double z) => Apply(M4.Compose(V3.Zero, Quat.Identity, new V3(x, y, z)));
        public MeshData ToNonIndexed()
        {
            if (I == null) return Clone(); float[] Pick(float[] a, int s) { if (a == null) return null; var o = new float[I.Length * s]; for (int i = 0; i < I.Length; i++) for (int k = 0; k < s; k++) o[i * s + k] = a[I[i] * s + k]; return o; }
            var m = new MeshData { P = Pick(P, 3), N = Pick(N, 3), UV = Pick(UV, 2), Material = Material }; if (Extra != null) foreach (var e in Extra) m.Set(e.Key, Pick(e.Value.data, e.Value.size), e.Value.size); return m;
        }
        /// <summary>three.js computeVertexNormals.</summary>
        public MeshData ComputeNormals()
        {
            N = new float[P.Length]; int n = I != null ? I.Length : P.Length / 3;
            for (int i = 0; i + 2 < n; i += 3)
            {
                int a = I != null ? I[i] : i, b = I != null ? I[i + 1] : i + 1, c = I != null ? I[i + 2] : i + 2; var pb = Pos(b); var f = (Pos(c) - pb).Cross(Pos(a) - pb);
                foreach (int v in new[] { a, b, c }) { N[v * 3] += (float)f.x; N[v * 3 + 1] += (float)f.y; N[v * 3 + 2] += (float)f.z; }
            }
            for (int i = 0; i < N.Length; i += 3) { double l = Math.Sqrt((double)N[i] * N[i] + (double)N[i + 1] * N[i + 1] + (double)N[i + 2] * N[i + 2]); if (l == 0) l = 1; N[i] = (float)(N[i] / l); N[i + 1] = (float)(N[i + 1] / l); N[i + 2] = (float)(N[i + 2] / l); } return this;
        }
        /// <summary>Joins meshes into one. Attributes that not every part has are dropped; mixed indexing becomes indexed.</summary>
        public static MeshData Merge(IList<MeshData> l)
        {
            var r = new MeshData(); if (l.Count == 0) return r; r.Material = l[0].Material; int nv = 0, ni = 0; bool nor = true, uv = true, ix = false; foreach (var m in l) { nv += m.VertexCount; ni += m.I != null ? m.I.Length : m.VertexCount; nor &= m.N != null; uv &= m.UV != null; ix |= m.I != null; }
            r.P = new float[nv * 3]; if (nor) r.N = new float[nv * 3]; if (uv) r.UV = new float[nv * 2]; if (ix) r.I = new int[ni]; int v = 0, k = 0;
            foreach (var m in l) { m.P.CopyTo(r.P, v * 3); if (nor) m.N.CopyTo(r.N, v * 3); if (uv) m.UV.CopyTo(r.UV, v * 2); if (ix) { int n = m.I != null ? m.I.Length : m.VertexCount; for (int i = 0; i < n; i++) r.I[k++] = v + (m.I != null ? m.I[i] : i); } v += m.VertexCount; }
            if (l[0].Extra != null) foreach (var e in l[0].Extra)
                {
                    bool all = true; foreach (var m in l) all &= m.Extra != null && m.Extra.TryGetValue(e.Key, out var a) && a.size == e.Value.size; if (!all) continue;
                    var d = new float[nv * e.Value.size]; int o = 0; foreach (var m in l) { var a = m.Extra[e.Key].data; a.CopyTo(d, o); o += a.Length; } r.Set(e.Key, d, e.Value.size);
                }
            return r;
        }
        public void Bounds(out V3 lo, out V3 hi) { lo = new V3(1e9, 1e9, 1e9); hi = -1 * lo; for (int i = 0; i < P.Length; i += 3) { lo = new V3(Math.Min(lo.x, P[i]), Math.Min(lo.y, P[i + 1]), Math.Min(lo.z, P[i + 2])); hi = new V3(Math.Max(hi.x, P[i]), Math.Max(hi.y, P[i + 1]), Math.Max(hi.z, P[i + 2])); } }
    }
}
