using Mono.Cecil.Cil;
using MonoMod.Cil;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using SystemOpCodes = System.Reflection.Emit.OpCodes;

namespace WritingMango.ILRunner
{
    internal static partial class Helpers
    {
        internal static ConcurrentDictionary<Type, int> Size = [];
        internal static MethodInfo m = typeof(Unsafe).GetMethod(nameof(Unsafe.SizeOf))!;
        public static unsafe VariableDefinition CreateLocalBackport<T>(this ILContext self)
        {
            return self.CreateLocalBackport(typeof(T));
        }
        public static unsafe VariableDefinition CreateLocalBackport(this ILContext self, Type t)
        {
            VariableDefinition newLocal = new(self.Import(t));
            self.Method.Body.Variables.Add(newLocal);
            return newLocal;
        }
        public static unsafe int SizeOf(Type t)
        {
            if (t.IsByRef || t.IsPointer)
            {
                return sizeof(nint);
            }
            else if (t.IsByRefLike)
            {
                if (Size.TryGetValue(t, out var i))
                {
                    return i;
                }
                DynamicMethod dm = new("", typeof(int), null);
                var il = dm.GetILGenerator();
                il.Emit(SystemOpCodes.Sizeof, t);
                il.Emit(SystemOpCodes.Ret);
                return Size[t] = (int)dm.Invoke(null, null)!;
            }
            else if (t.IsValueType)
            {
                return (int)m.MakeGenericMethod(t).Invoke(null, null)!;
            }
            else
            {
                return sizeof(nint);
            }
        }
    }
}
