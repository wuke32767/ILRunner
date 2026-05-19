using Mono.Cecil.Cil;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static WritingMango.ILRunner.RunnerFactory;

namespace WritingMango.ILRunner
{

    public unsafe partial class ILExecutionContext
    {
        internal StackValue Pop()
        {
            var r = Stack[^1];
            Stack.RemoveAt(Stack.Count - 1);
            if (r.type is StackValueType.Byref)
            {
                Deallocate(r.typeIf!.MakeByRefType(), (nint)r.value!);
            }
            else if (r.type is StackValueType.Like)
            {
                Deallocate(r.typeIf!, (nint)r.value!);
            }
            return r;
        }
        delegate void InplaceOperation(ref nint a, long b, bool flipped);
        // ni = 32bit ? i4 : i8
        //    i4 i8 ni &   F
        // i4 i4 i8 ni pf
        // i8 i8 i8 i8 pf
        // ni ni i8 ni pf
        // &  p  p  p 
        // F               F
        //
        // coreclr "supports" O operation, but what's the point?
        // should i keep it?
        // anyway it does not exists in valid csharp, fsharp and vb code so i will not implement them
        void NumericOp(Func<int, int, int> i4, Func<long, long, long> i8, Func<double, double, double> f, InplaceOperation p)
        {
            var b = Pop();
            var a = Pop();
            Assert(a.type is not StackValueType.Nullable and not StackValueType.None && b.type is not StackValueType.Nullable and not StackValueType.None, "type mismatch");
            if (a.type is StackValueType.Byref || b.type is StackValueType.Byref)
            {
                bool flip = false;
                if (b.type is StackValueType.Byref)
                {
                    flip = true;
                    (a, b) = (b, a);
                }
                Assert(b.TryReadAsInt64(false) is { } o, "type mismatch");
                Unsafe.SkipInit(out o);
                p(ref Unsafe.AsRef<nint>((void*)(nint)a.value!), o, flip);
                Stack.Add(a);
                return;
            }
            if (a.value is double fa)
            {
                Assert(b.value is double fb);
                Unsafe.SkipInit(out fb);
                Stack.Add(new(f(fa, fb), StackValueType.Struct));
                return;
            }
            {
                if (a.value is long la)
                {
                    Assert(b.TryReadAsInt64(false) is { } lb, "type mismatch");
                    Unsafe.SkipInit(out lb);
                    Stack.Add(new(i8(la, lb), StackValueType.Struct));
                    return;
                }
            }
            {
                if (b.value is long lb)
                {
                    Assert(a.TryReadAsInt64(false) is { } la, "type mismatch");
                    Unsafe.SkipInit(out la);
                    Stack.Add(new(i8(la, lb), StackValueType.Struct));
                    return;
                }
            }
            if (sizeof(nint) == 4)
            {
                nint ia;
                nint ib;
                if (a.value is nint na)
                {
                    ia = na;
                }
                else
                {
                    ia = (int)a.value!;
                }
                if (b.value is nint nb)
                {
                    ib = nb;
                }
                else
                {
                    ib = (int)b.value!;
                }
                Stack.Add(new(i4((int)ia, (int)ib), StackValueType.Struct));
                return;
            }
            else
            {
                {
                    if (a.value is nint la)
                    {
                        Assert(b.TryReadAsInt64(false) is { } lb, "type mismatch");
                        Unsafe.SkipInit(out lb);
                        Stack.Add(new(i8(la, lb), StackValueType.Struct));
                        return;
                    }
                }
                {
                    if (b.value is nint lb)
                    {
                        Assert(a.TryReadAsInt64(false) is { } la, "type mismatch");
                        Unsafe.SkipInit(out la);
                        Stack.Add(new(i8(la, lb), StackValueType.Struct));
                        return;
                    }
                }
                Stack.Add(new(i4((int)a.value!, (int)b.value!), StackValueType.Struct));
                return;
            }
        }
        void NumericNop(Func<int, int> i4, Func<long, long> i8, Func<double, double> f)
        {
            var a = Pop();
            Assert(a.type is not StackValueType.Nullable and not StackValueType.None, "type mismatch");
            if (a.value is double fa)
            {
                Stack.Add(new(f(fa), StackValueType.Struct));
                return;
            }
            {
                if (a.value is long la)
                {
                    Stack.Add(new(i8(la), StackValueType.Struct));
                    return;
                }
            }
            if (sizeof(nint) == 4)
            {
                nint ia;
                if (a.value is nint na)
                {
                    ia = na;
                }
                else
                {
                    ia = (int)a.value!;
                }
                Stack.Add(new(i4((int)ia), StackValueType.Struct));
                return;
            }
            else
            {
                if (a.value is nint la)
                {
                    Stack.Add(new(i8(la), StackValueType.Struct));
                    return;
                }
                Stack.Add(new(i4((int)a.value!), StackValueType.Struct));
                return;
            }
        }

        void Conv(int w, bool s)
        {
            var x = Pop();
            var y = x.TryReadAsInt64(s);
            if (y is not { } i)
            {
                var f = (double)x.value!;
                i = (long)f;
            }
            Stack.Add(new(
                s switch
                {
                    true => w switch
                    {
                        8 => (object)i,
                        4 => (int)i,
                        2 => (int)(short)i,
                        1 => (int)(sbyte)i,
                        _ => AsserT<object>("INTERNAL ERROR"),
                    },
                    false => w switch
                    {
                        8 => (object)i,
                        4 => (int)i,
                        2 => (int)(ushort)i,
                        1 => (int)(byte)i,
                        _ => AsserT<object>("INTERNAL ERROR"),
                    },
                }, StackValueType.Struct));
        }
        void ConvO(int w, bool s, bool ts)
        {
            var x = Pop();
            var y = x.TryReadAsInt64(s);
            if (y is not { } i)
            {
                var f = (double)x.value!;
                if (s)
                {
                    checked
                    {
                        i = (long)f;
                    }
                }
                else
                {
                    i = (long)checked((ulong)f);
                }
            }
            var z = (ulong)i;
            if (ts)
            {
                Stack.Add(new(
                    w switch
                    {
                        8 when s => (long)checked((long)i),
                        4 when s => (int)checked((int)i),
                        2 when s => (int)checked((short)i),
                        1 when s => (int)checked((sbyte)i),
                        8 => (long)checked((long)z),
                        4 => (int)checked((int)z),
                        2 => (int)checked((short)z),
                        1 => (int)checked((sbyte)z),
                        _ => AsserT<object>("INTERNAL ERROR"),
                    }, StackValueType.Struct));

            }
            else
            {
                Stack.Add(new((object?)(w switch
                {
                    8 when s => (long)checked((ulong)i),
                    4 when s => (int)checked((uint)i),
                    2 when s => (int)checked((ushort)i),
                    1 when s => (int)checked((byte)i),
                    8 => (long)checked((ulong)z),
                    4 => (int)checked((uint)z),
                    2 => (int)checked((ushort)z),
                    1 => (int)checked((byte)z),
                    _ => AsserT<object>("INTERNAL ERROR"),
                }), StackValueType.Struct));
            }

        }

        void ConvF(int w, bool s)
        {
            var x = Pop();
            var y = x.TryReadAsInt64(s);
            if (y is { } i)
            {
                Stack.Add(new(
                    w switch
                    {
                        8 when s => (double)i,
                        4 when s => (double)(float)i,
                        8 => (double)(ulong)i,
                        4 => (double)(float)(ulong)i,
                        _ => AsserT<double>("INTERNAL ERROR"),
                    }, StackValueType.Struct));
            }
            else
            {
                Assert(x.value is double, "type mismatch");
                Stack.Add(x);
            }
        }

        void StIndCore<T>()
        {
            var val = Pop();
            var addr = Pop().TryReadAsInt64(false);
            Assert(addr is { }, "type mismatch");
            CreateLocalTemplate(typeof(T)).WithValue((nint)addr.Value).Write(val);
        }

        bool IsTrue(StackValue p)
        {
            Assert(p.TryReadAsInt64(false, false) is { } o, "type mismatch");
            Unsafe.SkipInit(out o);
            return o != 0;
        }
        enum Compared
        {
            Eq = 1, Gt = 2, Lt = 4,
        }
        bool Compare2(bool un, Compared f)
        {
            var b = Pop();
            var a = Pop();
            return (Compare(a, b, un) & f) != 0;
        }
        Compared Compare(StackValue p, StackValue q, bool un)
        {
            Assert(p.type is not StackValueType.Like and not StackValueType.Nullable);
            if (p.value is double pf && q.value is double qf)
            {
                if (double.IsNaN(pf) || double.IsNaN(qf))
                {
                    if (un)
                    {
                        return Compared.Eq | Compared.Gt | Compared.Lt;
                    }
                    else
                    {
                        return 0;
                    }
                }
                else
                {
                    return cmp(pf.CompareTo(qf));
                }
            }
            var pi = p.TryReadAsInt64(!un, true);
            var qi = q.TryReadAsInt64(!un, true);
            if (pi is not { } px || qi is not { } qx)
            {
                if (p.TryReadAsObject(out var po) && q.TryReadAsObject(out var qo))
                {
                    if (po == qo)
                    {
                        return Compared.Eq;
                    }
                    px = Unsafe.As<object?, long>(ref po);
                    qx = Unsafe.As<object?, long>(ref qo);
                    if (px == qx)
                    {
                        return Compared.Gt;
                    }
                }
                else
                {
                    Assert(false, "type mismatch");
                    return 0;
                }
            }
            if (un)
            {
                return cmp(((ulong)px).CompareTo((ulong)qx));
            }
            else
            {
                return cmp(px.CompareTo(qx));
            }
            static Compared cmp(int of) => of switch
            {
                0 => Compared.Eq,
                > 0 => Compared.Gt,
                < 0 => Compared.Lt,
            };
        }
        public bool IsInst(Type t, out object? o)
        {
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                t = t.GetGenericArguments()[0];
            }
            Assert(Stack[^1].TryReadAsObject(out o), "type mismatch");
            if (o is not null && !o.GetType().IsAssignableTo(t))
            {
                return false;
            }
            return true;
        }
        internal Array GetArray()
        {
            Assert(Pop().TryReadAsObject(out var f), "type mismatch");
            if (f is not Array arr || !arr.GetType().IsSZArray)
            {
                throw new InvalidCastException("not array");
            }

            return arr;
        }
        internal Array GetArray2()
        {
            Assert(Pop().TryReadAsObject(out var f), "type mismatch");
            if (f is not Array arr)
            {
                throw new InvalidCastException("not array");
            }

            return arr;
        }
        internal abstract class TypedOperationBase
        {
            public abstract void Unbox(ILExecutionContext self);
            public abstract void Ldobj(ILExecutionContext self);
            public abstract void Stobj(ILExecutionContext self);
            internal abstract void Ldelem(ILExecutionContext self);
            internal abstract void Ldelema(ILExecutionContext self);
            internal abstract void Stelem(ILExecutionContext self);
        }
        internal class TypedOperation<T>() : TypedOperationBase
        {
            internal class TypedStructOperation<U> where U : struct
            {
                Type URef = typeof(U).MakeByRefType();
                readonly LocalValue localValue = CreateLocalTemplate(typeof(U).MakeByRefType());
                public void Unbox(ILExecutionContext self)
                {
                    var v = self.Stack[^1];
                    Assert(typeof(T).IsValueType, "type mismatch");
                    Assert(v.TryReadAsObject(out var o), "type mismatch");

                    var addr = self.Allocate(URef);
                    var loc = localValue.WithValue(addr);
                    var h = GCHandle.Alloc(o, GCHandleType.Pinned);
                    try
                    {
                        var c = (nint)Unsafe.AsPointer(ref Unsafe.Unbox<U>(o!));
                        loc.Write(new(c, StackValueType.Struct));
                    }
                    finally
                    {
                        h.Free();
                    }
                    self.Pop();
                    self.Stack.Add(loc.Copy(addr));
                }
            }
            object? Struct;
            public object CreateStruct()
            {
                try
                {
                    return Activator.CreateInstance(typeof(TypedStructOperation<>).MakeGenericType(typeof(T), typeof(T)))!;
                }
                catch
                {
                    return AsserT<object>("bad instruction");
                }
            }
            readonly LocalValue localValue = CreateLocalTemplate(typeof(T));
            readonly LocalValue localValueRef = CreateLocalTemplate(typeof(T).MakeByRefType());
            Action<ILExecutionContext>? Unboxer;
            public Action<ILExecutionContext> InitStruct()
            {
                Struct ??= CreateStruct();
                return Struct.GetType().GetMethod("Unbox")!.CreateDelegate<Action<ILExecutionContext>>(Struct);
            }
            public override void Unbox(ILExecutionContext self)
            {
                Unboxer ??= InitStruct();
                Unboxer(self);
            }
            internal override void Ldelema(ILExecutionContext self)
            {
                var addr = self.Allocate(typeof(T).MakeByRefType());
                Assert(self.Pop().TryReadAsInt64(true) is { } ind, "type mismatch");
                Unsafe.SkipInit(out ind);
                T[] v = (T[])self.GetArray2();
#pragma warning disable CS8500
                fixed (T* ptr = v)
                {
                    var got = (nint)Unsafe.AsPointer(ref v[ind]);
                    Unsafe.Write((void*)addr, got);
                    var loc = localValueRef.WithValue(addr);
                    // as long as nobody can break when fromaddr == toaddr...
                    // or optimize to manually construct?
                    self.Stack.Add(loc.Copy(addr));
                }
#pragma warning restore CS8500
            }
            internal override void Ldelem(ILExecutionContext self)
            {
                Assert(self.Pop().TryReadAsInt64(true) is { } ind, "type mismatch");
                Unsafe.SkipInit(out ind);
                T[] v = (T[])self.GetArray2();
                var r = v[ind];
                var loc = localValue.WithValue(ref r);
                self.Stack.Add(loc.Copyful(self));
            }
            internal override void Stelem(ILExecutionContext self)
            {
                var val = self.Pop();
                Assert(self.Pop().TryReadAsInt64(true) is { } ind, "type mismatch");
                Unsafe.SkipInit(out ind);
                T[] arr = (T[])self.GetArray2();
                T value = default!;
                var loc = localValue.WithValue((nint)Unsafe.AsPointer(ref value));
                loc.Write(val);
                arr[ind] = value;
            }
            public override void Stobj(ILExecutionContext self)
            {
                var slot = CreateLocalTemplate(typeof(T));
                var value = self.Pop();
                ref var r = ref self.Pop().TryReadAsByRef<T>(out var success);
                Assert(success, "type mismatch");
                // unsafe
                slot.WithValue((nint)Unsafe.AsPointer(ref r)).Write(value);
            }
            public override void Ldobj(ILExecutionContext self)
            {
                var slot = CreateLocalTemplate(typeof(T));
                var slotMem = slot.AllocForCopy(self);
                ref var r = ref self.Pop().TryReadAsByRef<T>(out var success);
                Assert(success, "type mismatch");
                // unsafe
                self.Stack.Add(slot.WithValue((nint)Unsafe.AsPointer(ref r)).Copy(slotMem));
            }

        }

        internal static ConcurrentDictionary<Type, TypedOperationBase> TypedOp = [];
        public void TypedLdobj(Type t)
        {
            var op = OpGetter(t);
            op.Ldobj(this);
        }
        public void TypedStobj(Type t)
        {
            var op = OpGetter(t);
            op.Stobj(this);
        }

        internal void Ldelem(Type t)
        {
            var op = OpGetter(t);
            op.Ldelem(this);
        }
        internal void Ldelema(Type t)
        {
            var op = OpGetter(t);
            op.Ldelema(this);
        }
        internal void Stelem(Type t)
        {
            var op = OpGetter(t);
            op.Stelem(this);
        }
        internal void UnboxNN(Type t)
        {
            var op = OpGetter(t);
            op.Unbox(this);
        }

        internal static TypedOperationBase OpGetter(Type t)
        {
            if (!TypedOp.TryGetValue(t, out var op))
            {
                TypedOp[t] = op = (TypedOperationBase)Activator.CreateInstance(typeof(TypedOperation<>).MakeGenericType(t)!)!;
            }
            return op;
        }
        internal void Unbox(Type t)
        {
            Assert(t.IsValueType, "type mismatch");
            if (!IsInst(t, out var o))
            {
                throw new InvalidCastException();
            }
            else
            {
                Pop();
                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Nullable<>))
                {
                    Stack.Add(new(o, StackValueType.Nullable, t.GetGenericArguments()[0]));
                }
                else
                {
                    if (t.IsEnum)
                    {
                        o = Convert.ChangeType(o, t.GetEnumUnderlyingType());
                    }
                    Stack.Add(new(o, StackValueType.Struct));
                }
            }
        }
        private void Leaving(int to, int exinf)
        {
            Stack.Clear();
            var at = exinf;
            while (0 <= at && at < exBlocks.Length)
            {
                ref var cur = ref exBlocks[at];
                var (tof, tot) = cur.Range;
                if (tof <= ProgramCounter && ProgramCounter < tot)
                {
                    break;
                }
                cur.Reset();
                switch (cur.Type)
                {
                    case ExceptionHandlerType.Finally:
                        //Assert(cur.Trying, "can't leave finally clause");
                        cur.PCUnwinding = to;
                        to = cur.CatchFrom;
                        cur.Trying = false;
                        goto done;
                    case ExceptionHandlerType.Filter when !cur.Trying:
                    case ExceptionHandlerType.Catch when !cur.Trying:
                        cur.Reset();
                        break;
                    case ExceptionHandlerType.Fault:
                    case ExceptionHandlerType.Catch:
                    case ExceptionHandlerType.Filter:
                        break;
                }
                at = cur.SearchNext;
            }
        done:
            ProgramCounter = to;
            return;
        }
    }

}
