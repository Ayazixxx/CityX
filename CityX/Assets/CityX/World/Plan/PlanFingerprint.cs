#if CITYX_BENCH || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace CityX.World.Plan
{
    /// <summary>
    /// One number for everything a finished plan holds, doubles to the last bit: the same from every kind of build and after every speed-up, or two
    /// players' cities differ (each works the city out alone). A field marked [NonSerialized] is left out: worked out from the others, only to
    /// find things sooner. For measuring only (PlanTimeProbe, UI.SelectFrameBenchmark, tools/cityplan worldtime).
    /// </summary>
    public static class PlanFingerprint
    {
        private sealed class Same : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);

            int IEqualityComparer<object>.GetHashCode(object o) => RuntimeHelpers.GetHashCode(o);
        }

        private sealed class Walk
        {
            private readonly Dictionary<object, int> _met = new Dictionary<object, int>(new Same());
            private readonly Queue<object> _left = new Queue<object>();
            private readonly Dictionary<Type, FieldInfo[]> _fields = new Dictionary<Type, FieldInfo[]>();

            public ulong Sum { get; private set; } = 14695981039346656037UL;

            public long Values { get; private set; }

            public void Go(object from)
            {
                Value(from);
                while (_left.Count > 0)
                {
                    object next = _left.Dequeue();
                    if (next is IDictionary pairs)
                    {
                        foreach (DictionaryEntry pair in pairs)
                        {
                            Value(pair.Key);
                            Value(pair.Value);
                        }
                    }
                    else if (next is IEnumerable many)   // (what it holds, not how: a list's spare room and a set's buckets are no part of the city)
                    {
                        foreach (object one in many)
                        {
                            Value(one);
                        }
                    }
                    else
                    {
                        Fields(next);
                    }
                }
            }

            private void Add(long bits)
            {
                Values++;
                Sum = unchecked((Sum ^ (ulong)bits) * 1099511628211UL);
                Sum ^= Sum >> 29;
            }

            private void Value(object value)
            {
                switch (value)
                {
                    case null: Add(0); return;
                    case double d: Add(BitConverter.DoubleToInt64Bits(d)); return;
                    case float f: Add(BitConverter.DoubleToInt64Bits(f)); return;
                    case string s: foreach (char c in s) Add(c); return;
                    case bool b: Add(b ? 1 : 2); return;
                    case ulong u: Add(unchecked((long)u)); return;
                    case Delegate _: return;
                }
                Type type = value.GetType();
                if (type.IsPrimitive || type.IsEnum)
                {
                    Add(Convert.ToInt64(value));
                }
                else if (type.IsValueType)
                {
                    Fields(value);
                }
                else if (type == typeof(object))
                {
                    return;   // a lock
                }
                else
                {
                    if (!_met.TryGetValue(value, out int number))
                    {
                        _met.Add(value, number = _met.Count + 1);
                        _left.Enqueue(value);
                    }
                    Add(number);
                }
            }

            private void Fields(object of)
            {
                Type type = of.GetType();
                if (!_fields.TryGetValue(type, out FieldInfo[] fields))
                {
                    var all = new List<FieldInfo>();
                    for (Type t = type; t != null && t != typeof(object); t = t.BaseType)
                    {
                        all.AddRange(t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
                    }
                    all.RemoveAll(field => field.IsDefined(typeof(NonSerializedAttribute), false));
                    all.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
                    _fields.Add(type, fields = all.ToArray());
                }
                foreach (FieldInfo field in fields)
                {
                    Value(field.GetValue(of));
                }
            }
        }

        public static string Of(PlanWorld plan)
        {
            var walk = new Walk();
            walk.Go(plan);
            return $"{walk.Sum:x16} over {walk.Values} values";
        }
    }
}
#endif
