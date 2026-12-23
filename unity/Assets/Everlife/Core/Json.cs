using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Everlife.Core
{
    /// <summary>A class that needs to see the raw JSON after it was read.</summary>
    public interface IJsonFix { void Fix(Map<object> raw); }

    /// <summary>
    /// JSON reading and writing without any package. Field names are the JSON names, so saves made by the
    /// browser version can be opened as they are.
    /// </summary>
    public static class Json
    {
        // ---- text -> tree: Map&lt;object&gt;, List&lt;object&gt;, string, double, bool, null ----
        public static object Parse(string s) { int i = 0; var v = Value(s, ref i); Skip(s, ref i); if (i != s.Length) throw new FormatException("JSON: extra text at " + i); return v; }
        static void Skip(string s, ref int i) { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t' || s[i] == '\ufeff')) i++; }
        static object Value(string s, ref int i)
        {
            Skip(s, ref i); if (i >= s.Length) throw new FormatException("JSON: unexpected end"); char c = s[i];
            if (c == '{')
            {
                var m = new Map<object>(); i++; Skip(s, ref i); if (s[i] == '}') { i++; return m; }
                while (true) { Skip(s, ref i); string k = Str(s, ref i); Skip(s, ref i); if (s[i++] != ':') throw new FormatException("JSON: ':' expected at " + i); m[k] = Value(s, ref i); Skip(s, ref i); char d = s[i++]; if (d == '}') return m; if (d != ',') throw new FormatException("JSON: ',' expected at " + i); }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Skip(s, ref i); if (s[i] == ']') { i++; return l; }
                while (true) { l.Add(Value(s, ref i)); Skip(s, ref i); char d = s[i++]; if (d == ']') return l; if (d != ',') throw new FormatException("JSON: ',' expected at " + i); }
            }
            if (c == '"') return Str(s, ref i);
            if (string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int a = i; while (i < s.Length && "+-.eE0123456789".IndexOf(s[i]) >= 0) i++;
            if (a == i) throw new FormatException("JSON: unexpected '" + c + "' at " + i);
            return double.Parse(s.Substring(a, i - a), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
        static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("JSON: text expected at " + i); i++; int a = i;
            while (s[i] != '"' && s[i] != '\\') i++; if (s[i] == '"') return s.Substring(a, i++ - a);
            var b = new StringBuilder(s, a, i - a, 256);
            while (s[i] != '"')
            {
                if (s[i] != '\\') { b.Append(s[i++]); continue; }
                char e = s[++i]; i++;
                switch (e) { case 'n': b.Append('\n'); break; case 't': b.Append('\t'); break; case 'r': b.Append('\r'); break; case 'b': b.Append('\b'); break; case 'f': b.Append('\f'); break; case 'u': b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); i += 4; break; default: b.Append(e); break; }
            }
            i++; return b.ToString();
        }

        // ---- tree -> objects ----
        static readonly Dictionary<Type, Dictionary<string, FieldInfo>> Cache = new Dictionary<Type, Dictionary<string, FieldInfo>>();
        static Dictionary<string, FieldInfo> Fields(Type t)
        {
            lock (Cache) { if (Cache.TryGetValue(t, out var known)) return known; } var f = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);
            foreach (var x in t.GetFields(BindingFlags.Public | BindingFlags.Instance)) f[x.Name] = x; lock (Cache) Cache[t] = f; return f;
        }
        public static T Read<T>(string json) => To<T>(Parse(json));
        public static T To<T>(object tree) { var o = To(typeof(T), tree); return o == null ? default : (T)o; }
        public static object To(Type t, object j)
        {
            if (j == null) return t.IsValueType && Nullable.GetUnderlyingType(t) == null ? Activator.CreateInstance(t) : null;
            t = Nullable.GetUnderlyingType(t) ?? t;
            if (t == typeof(object) || t == typeof(Map<object>)) return j;
            if (t == typeof(string)) return j as string ?? Convert.ToString(j, CultureInfo.InvariantCulture);
            if (t == typeof(double)) return Num(j); if (t == typeof(int)) return (int)Num(j); if (t == typeof(long)) return (long)Num(j);
            if (t == typeof(bool)) return j is bool b ? b : Num(j) != 0;
            if (t == typeof(Cell)) { var l = (List<object>)j; return new Cell((int)Num(l[0]), (int)Num(l[1])); }
            if (t.IsArray) { var l = (List<object>)j; var et = t.GetElementType(); var a = Array.CreateInstance(et, l.Count); for (int i = 0; i < l.Count; i++) a.SetValue(To(et, l[i]), i); return a; }
            if (typeof(IMap).IsAssignableFrom(t)) { var m = (IMap)Activator.CreateInstance(t); foreach (var p in (Map<object>)j) m.SetRaw(p.Key, To(m.ValueType, p.Value)); return m; }
            if (typeof(IList).IsAssignableFrom(t)) { var r = (IList)Activator.CreateInstance(t); var et = t.GetGenericArguments()[0]; foreach (var x in (List<object>)j) r.Add(To(et, x)); return r; }
            var o = Activator.CreateInstance(t); var fs = Fields(t); var raw = (Map<object>)j;
            foreach (var p in raw) if (fs.TryGetValue(p.Key, out var f)) { if (p.Value == null && f.FieldType.IsValueType) continue; f.SetValue(o, To(f.FieldType, p.Value)); }
            if (o is IJsonFix x2) x2.Fix(raw); return o;
        }
        static double Num(object j) => j is double d ? d : j is bool b ? (b ? 1 : 0) : double.Parse((string)j, CultureInfo.InvariantCulture);

        // ---- objects -> text ----
        public static string Write(object o) { var b = new StringBuilder(); Put(b, o); return b.ToString(); }
        static void Put(StringBuilder b, object o)
        {
            switch (o)
            {
                case null: b.Append("null"); return;
                case string s: Quote(b, s); return;
                case bool v: b.Append(v ? "true" : "false"); return;
                case double d: b.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : Text(d)); return;
                case int i: b.Append(i.ToString(CultureInfo.InvariantCulture)); return;
                case long l: b.Append(l.ToString(CultureInfo.InvariantCulture)); return;
                case Cell c: b.Append('[').Append(c.x).Append(',').Append(c.z).Append(']'); return;
                case IMap m: { b.Append('{'); bool f = true; foreach (var p in m.Raw()) { if (!f) b.Append(','); f = false; Quote(b, p.Key); b.Append(':'); Put(b, p.Value); } b.Append('}'); return; }
                case IList l: { b.Append('['); for (int i = 0; i < l.Count; i++) { if (i > 0) b.Append(','); Put(b, l[i]); } b.Append(']'); return; }
            }
            b.Append('{'); bool first = true;
            foreach (var p in Fields(o.GetType()))
            {
                var v = p.Value.GetValue(o); if (v == null ? !p.Value.IsDefined(typeof(KeepNull), false) : (v is int || v is double) && p.Value.IsDefined(typeof(SkipZero), false) && Convert.ToDouble(v) == 0) continue;
                if (!first) b.Append(','); first = false; Quote(b, p.Key); b.Append(':'); Put(b, v);
            }
            b.Append('}');
        }
        static string Text(double d) { string s = d.ToString("R", CultureInfo.InvariantCulture); return double.Parse(s, CultureInfo.InvariantCulture) == d ? s : d.ToString("G17", CultureInfo.InvariantCulture); }
        static void Quote(StringBuilder b, string s)
        {
            b.Append('"'); foreach (char c in s) switch (c) { case '"': b.Append("\\\""); break; case '\\': b.Append("\\\\"); break; case '\n': b.Append("\\n"); break; case '\r': b.Append("\\r"); break; case '\t': b.Append("\\t"); break; default: if (c < 32) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c); break; }
            b.Append('"');
        }
    }
    /// <summary>Write this field even when it is empty: the browser version tells "null" from "missing".</summary>
    [AttributeUsage(AttributeTargets.Field)] public sealed class KeepNull : Attribute { }
    /// <summary>Left out of the save when 0: the original has its own value for what is missing.</summary>
    [AttributeUsage(AttributeTargets.Field)] public sealed class SkipZero : Attribute { }
}
