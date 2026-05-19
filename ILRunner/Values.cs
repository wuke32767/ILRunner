using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace WritingMango.ILRunner
{
    public enum StackValueType
    {
        None, Struct, Nullable, Byref, Like, Pinned,
    }
    // int:               box[int],                           Struct,   garbage
    //          CLI int type
    //          not guaranteed to store type
    // int?:              box[int],                           Nullable, int
    //          i hate you.
    // Int128:            box[Int128],                        Struct,   garbage
    //          CLI valuetype type
    // string:            object,                             None,     garbage
    //          type erasure, does not distinguish objects
    //          CLI O type
    // box[int]:          box[int],                           None,     garbage
    //          a boxed int does is an object
    // string*:           box[nint],                          Struct,   garbage
    // int*:              box[nint],                          Struct,   garbage
    //          pointer types can't be boxed, so save as underlying nint
    //          CLI native int type
    // int&:              box[nint gc[int&]*],                ByRef,    int
    //          nint T means it saves as nint but represents T
    //          gc[T]* means it's a T* and points at a local var
    //          this keeps gc tracking
    // Span<int>:         box[nint gc[Span<int>]*],           Like,     Span<int>
    //          almost same as int&.
    // Span<int>*:        box[nint Span<int>*],               Struct,   garbage
    // Span<int>&:        box[nint Span<int>*],               Struct,   garbage
    //          doesn't distinguish between Span<int>& and Span<int>*.
    //          compare to int&, it is a managed pointer, and is used for gc tracking.
    //          why do i need managed pointer when gc does not track Span<int>&?
    // (int&)&:           box[nint int&*],                    Struct,   garbage
    //          it's not valid metadata type
    //          loses gc tracking because why
    // Span<int>& ldxxxa: box[nint gc[Span<int>]*],           Struct,   garbage
    //          but, it still have to point at valid Span<int>.
    // Span<int> ldxxx:   box[nint gc tmp[Span<int>]*],       Like,     Span<int>
    //          original value may be changed, clone it to a tmp local var.
    // short:             box[int],                           Struct,   garbage
    //          CLI int type
    // float:             box[may be double],                 Struct,   garbage
    //          CLI F type
    public unsafe struct StackValue(object? value, StackValueType type, Type? typeIf = null)
    {
        public object? value = value;
        public Type? typeIf = typeIf;
        public StackValueType type = type;

        public readonly T ReadAsRef<T>()
        {
            RunnerFactory.Assert(TryReadAsRef<T>(out var r), "type mismatch");
            return r;
        }
        public readonly bool TryReadAsRef<T>([NotNullWhen(true)] out T? ret)
        {
            if (type is StackValueType.Byref)
            {
#pragma warning disable CS8500
                ret = **(T**)(nint)value!;
#pragma warning restore CS8500
                return true;
            }
            if (TryReadAsInt64(false, true) is { } addr)
            {
#pragma warning disable CS8500
                ret = *(T*)(nint)addr!;
#pragma warning restore CS8500
                return true;
            }
            ret = default;
            return false;
        }

        public readonly object? ReadAsObject()
        {
            RunnerFactory.Assert(TryReadAsObject(out var r), "type mismatch");
            return r;
        }
        public readonly bool TryReadAsObject(out object? o)
        {
            if (type is StackValueType.None)
            {
                o = value;
                return true;
            }
            o = null;
            return false;
        }
        public readonly long ReadAsInt64(bool signed, bool noobj = true)
        {
            RunnerFactory.Assert(TryReadAsInt64(signed, noobj) is { } r, "type mismatch");
            Unsafe.SkipInit(out r);
            return r;
        }
        public readonly long? TryReadAsInt64(bool signed, bool noobj = true)
        {
            if (type is StackValueType.Byref)
            {
                return *(nint*)(nint)value!;
            }
            else if (type is StackValueType.None)
            {
                if (noobj)
                {
                    return null;
                }
                var b = value;
                var n = Unsafe.As<object?, nint>(ref b);
                if (signed)
                {
                    return n;
                }
                else
                {
                    return (long)(ulong)(nuint)n;
                }
            }
            else if (type is StackValueType.Struct)
            {
                nint n;
                if (value is int i)
                {
                    if (signed)
                    {
                        return i;
                    }
                    else
                    {
                        return (uint)i;
                    }
                }
                else if (value is long l)
                {
                    return l;
                }
                else if (value is nint nn)
                {
                    n = nn;
                }
                else
                {
                    return null;
                }
                if (signed)
                {
                    return n;
                }
                else
                {
                    return (long)(ulong)(nuint)n;
                }
            }
            return null;
        }
        public readonly ref T ReadAsByRef<T>(bool noobj = true)
        {
            ref T r = ref TryReadAsByRef<T>(out var s, noobj);
            RunnerFactory.Assert(s, "type mismatch");
            return ref r;
        }
        public readonly ref T TryReadAsByRef<T>(out bool success, bool noobj = true)
        {
            success = false;
            if (type is StackValueType.Byref)
            {
                success = true;
                return ref Unsafe.AsRef<T>(*(void**)(nint)value!);
            }
            else if (type is StackValueType.None)
            {
                if (noobj)
                {
                    return ref Unsafe.NullRef<T>();
                }
                var b = value;
                success = true;
                return ref Unsafe.AsRef<T>((void*)Unsafe.As<object?, nint>(ref b));
            }
            else if (type is StackValueType.Struct)
            {
                nint n;
                if (value is int i)
                {
                    n = i;
                }
                else if (value is long l)
                {
                    n = (nint)l;
                }
                else if (value is nint nn)
                {
                    n = nn;
                }
                else
                {
                    return ref Unsafe.NullRef<T>();
                }
                success = true;
                return ref Unsafe.AsRef<T>((void*)n);
            }
            return ref Unsafe.NullRef<T>();
        }

        internal StackValue CloneIf(ILExecutionContext exec)
        {
            var x = AllocForClone(exec);
            return Clone(x.addr, x.size);
        }
        internal (nint addr, uint size) AllocForClone(ILExecutionContext exec)
        {
            if (type is StackValueType.Like)
            {
                return exec.AllocateAndGetSize(typeIf!);
            }
            else if (type is StackValueType.Byref)
            {
                return exec.AllocateAndGetSize(typeIf!.MakeByRefType());
            }
            else
            {
                return (0, 0);
            }
        }
        internal StackValue Clone(nint exec, uint size)
        {
            if (type is StackValueType.Like)
            {
                Unsafe.CopyBlock((void*)exec, (void*)(nint)value!, size);
                return new StackValue(exec, type, typeIf);
            }
            else if (type is StackValueType.Byref)
            {
                Unsafe.CopyBlock((void*)exec, (void*)(nint)value!, size);
                return new StackValue(exec, type, typeIf);
            }
            else
            {
                return this;
            }
        }
        //internal unsafe readonly nint AllocForCopy(RunnerMaker.ExecutionContext exec)
        //{
        //    return 0;
        //}

        // byref or like
        [MemberNotNullWhen(true, nameof(typeIf))]
        public readonly bool indirect => type is StackValueType.Byref or StackValueType.Like;
    }
    // local, tmp or arg proxy.
    // value always points at local var with exact type.
    //
    // so does not support write barrier.
    //
    // int:              _, Struct,     int,        garbage
    // int?:             _, Nullable,   int,        garbage
    // int[] pinned:     _, Pinned,     int[],      garbage
    // float:            _, Struct,     float,      garbage
    // Int128:           _, Struct,     Int128,     garbage
    // string:           _, None,       string,     garbage
    // int&:             _, ByRef,      int,        garbage
    // int*:             _, Struct,     int*,       garbage
    // Span<int>:        _, Like,       Span<int>,  16
    // Span<int>&:       _, Struct,     Span<int>&, garbage
    // Span<int>*:       _, Struct,     Span<int>*, garbage
    [DebuggerDisplay("{DebugView}")]
    public unsafe readonly struct LocalValue
    {
        public readonly nint value;
        public readonly StackValueType type;
        public readonly uint size;
        public readonly Type exactType;
        public readonly Type runtimeType;
        internal readonly LocalWriteHelperBase helper;

        internal LocalValue(nint value, StackValueType type, Type run, uint size = 0, LocalWriteHelperBase? helper = null)
        {
            this.value = value;
            this.type = type;
            this.size = size;
            this.exactType = type switch
        {
            StackValueType.Nullable => typeof(Nullable<>).MakeGenericType(run),
            StackValueType.Byref => run.MakeByRefType(),
            _ => run,
        };
            this.runtimeType = run;
            this.helper = helper!;
        }

#pragma warning disable CS8500
        public readonly object? DebugView => (value, type) switch
        {
            (0, _) => "no bound local var",
            (_, StackValueType.None) => *(object*)value,
            (_, StackValueType.Struct) => helper.ReadValueAnywayHelper(value),
            (_, StackValueType.Nullable) => helper.ReadNullableValueAnywayHelper(value),
            _ => "not supported",
        };
#pragma warning restore CS8500
        public readonly LocalValue WithValue(nint ins) => new(ins, type, runtimeType, size, helper);
        public readonly LocalValue WithValue<T>(ref T loc) => new((nint)Unsafe.AsPointer(ref loc), type, runtimeType, size, helper);
        public readonly StackValue Ref()
        {
            switch (type)
            {
                case StackValueType.Nullable:
                    {
                        return new(value, StackValueType.Struct/*, typeof(Nullable<>).MakeGenericType(runtimeType)*/);
                    }
                case StackValueType.None:
                case StackValueType.Struct:
                case StackValueType.Pinned:
                    {
                        if (runtimeType is { } && runtimeType.IsByRef)
                        {
                            return new(value, StackValueType.Struct);
                        }
                        // downgrade for now
                        return new(value, StackValueType.Struct/*, runtimeType*/);
                    }
                case StackValueType.Like:
                case StackValueType.Byref:
                    {
                        return new(value, StackValueType.Struct);
                    }
                default:
                    {
                        RunnerFactory.Assert(false, "unknown type");
                        return default;
                    }
            }
        }
        public unsafe readonly void Write(StackValue v)
        {
            switch (v.type)
            {
                // O
                case StackValueType.None:
                    {
                        var tar = v.value;
                        if (type is StackValueType.Struct && (runtimeType.IsPointer || runtimeType.IsByRef || runtimeType == typeof(nint)))
                        {
                        }
                        else
                        {
                            RunnerFactory.Assert(type is StackValueType.None or StackValueType.Pinned, "type mismatch");
                        }
                        Unsafe.Write((void*)value, tar);
                        break;
                    }
                case StackValueType.Nullable:
                    {
                        helper.WriteNullableAnywayHelper(value, v.value);
                        //Refl_Unsafe_WriteN.MakeGenericMethod(runtimeType).Invoke(null, [value, v.value]);
                        break;
                    }
                // int, nint, long, F, valuetype
                case StackValueType.Struct:
                    {
                        RunnerFactory.Assert(v.value is { }, "type mismatch");
                        var self = this;
                        if (v.TryReadAsInt64(true) is { } nv)
                        {
                            if (type is StackValueType.Byref)
                            {
                                WriteValueAnyway((nint)nv);
                            }
                            else if (runtimeType == typeof(byte))
                            {
                                WriteValueAnyway((byte)nv);
                            }
                            else if (runtimeType == typeof(sbyte))
                            {
                                WriteValueAnyway((sbyte)nv);
                            }
                            else if (runtimeType == typeof(bool))
                            {
                                WriteValueAnyway(nv != 0);
                            }
                            else if (runtimeType == typeof(short))
                            {
                                WriteValueAnyway((short)nv);
                            }
                            else if (runtimeType == typeof(ushort))
                            {
                                WriteValueAnyway((ushort)nv);
                            }
                            else if (runtimeType == typeof(int))
                            {
                                WriteValueAnyway((int)nv);
                            }
                            else if (runtimeType == typeof(uint))
                            {
                                WriteValueAnyway((uint)nv);
                            }
                            else if (runtimeType == typeof(nint) ||
                                runtimeType.IsPointer ||
                                runtimeType.IsByRef ||
                                !runtimeType.IsValueType)
                            {
                                WriteValueAnyway((nint)nv);
                            }
                            else if (runtimeType == typeof(long))
                            {
                                WriteValueAnyway(nv);
                            }
                            else if (runtimeType == typeof(char))
                            {
                                WriteValueAnyway((char)nv);
                            }
                            else
                            {
                                nv = v.TryReadAsInt64(false)!.Value;

                                if (runtimeType == typeof(ulong))
                                {
                                    WriteValueAnyway((ulong)nv);
                                }
                                else if (runtimeType == typeof(nuint))
                                {
                                    WriteValueAnyway((nint)nv);
                                }
                                else
                                {
                                    RunnerFactory.Assert(false, "type mismatch");
                                }
                            }
                        }
                        else if (v.value is double dv)
                        {
                            if (runtimeType == typeof(double))
                            {
                                WriteValueAnyway(dv);
                            }
                            else if (runtimeType == typeof(float))
                            {
                                WriteValueAnyway((float)dv);
                            }
                            else
                            {
                                RunnerFactory.Assert(false, "type mismatch");
                            }
                        }
                        else
                        {
                            RunnerFactory.Assert(v.value.GetType() == runtimeType, "type mismatch");
                            helper.WriteValueAnywayHelper(value, v.value);
                            //Refl_Unsafe_Write.MakeGenericMethod([runtimeType]).Invoke(null, [value, v.value]);
                        }
                        break;
                    }
                // valuetype?
                case StackValueType.Like:
                    {
                        RunnerFactory.Assert(runtimeType == v.typeIf, "type mismatch");
                        var o = (nint)v.value!;
                        Unsafe.CopyBlock((void*)value, (void*)o, (uint)size);
                        break;
                    }
                // &
                case StackValueType.Byref:
                    {
                        RunnerFactory.Assert(type == StackValueType.Byref || runtimeType.IsPointer || runtimeType.IsByRef || runtimeType == typeof(nint), "type mismatch");
                        var o = (nint)v.value!;
                        *(nint*)value = *(nint*)o;
                        break;
                    }
                default:
                    {
                        RunnerFactory.Assert(false, "unknown type");
                        break;
                    }
            }
        }
        internal unsafe readonly StackValue Copyful(ILExecutionContext exec)
        {
            return Copy(AllocForCopy(exec));
        }
        internal unsafe readonly nint AllocForCopy(ILExecutionContext exec)
        {
            if (type is StackValueType.Like)
            {
                return exec.Allocate(runtimeType);
            }
            else if (type is StackValueType.Byref)
            {
                return exec.Allocate(runtimeType.MakeByRefType());
            }
            return 0;
        }

        internal unsafe readonly StackValue Copy(nint to)
        {
            if (type is StackValueType.Pinned)
            {
                return new(Unsafe.Read<object?>((void*)value), StackValueType.None);
            }
            else if (type is StackValueType.Byref)
            {
                *(nint*)to = *(nint*)value;
                return new(to, type, runtimeType);
            }
            else if (type is StackValueType.Like)
            {
                Unsafe.CopyBlock((void*)to, (void*)value, (uint)size);
                //*(nint*)to = *(nint*)value;
                return new(to, type, runtimeType);
            }
            //var t = value.GetType();
            object? got;
            if (type is StackValueType.Struct)
            {
                if (runtimeType == typeof(nuint))
                {
                    got = (nint)ReadValueAnyway<nuint>();
                }
                else if (runtimeType == typeof(ulong))
                {
                    got = (long)ReadValueAnyway<ulong>();
                }
                else if (runtimeType == typeof(uint))
                {
                    got = (int)ReadValueAnyway<uint>();
                }
                else if (runtimeType == typeof(ushort))
                {
                    got = (int)ReadValueAnyway<ushort>();
                }
                else if (runtimeType == typeof(short))
                {
                    got = (int)ReadValueAnyway<short>();
                }
                else if (runtimeType == typeof(byte))
                {
                    got = (int)ReadValueAnyway<byte>();
                }
                else if (runtimeType == typeof(sbyte))
                {
                    got = (int)ReadValueAnyway<sbyte>();
                }
                else if (runtimeType == typeof(bool))
                {
                    got = ReadValueAnyway<bool>() ? 1 : 0;
                }
                else if (runtimeType == typeof(char))
                {
                    got = (int)(ushort)ReadValueAnyway<char>();
                }
                else if (runtimeType == typeof(float))
                {
                    got = (double)ReadValueAnyway<float>();
                }
                else if (runtimeType.IsPointer || runtimeType.IsByRef)
                {
                    got = ReadValueAnyway<nint>();
                }
                else
                {
                    got = helper.ReadValueAnywayHelper(value);
                    //Refl_Unsafe_Read.MakeGenericMethod(runtimeType).Invoke(null, [value])!;
                }
            }
            else if (type is StackValueType.Nullable)
            {
                got = helper.ReadNullableValueAnywayHelper(value);
                //Refl_Unsafe_Read.MakeGenericMethod(typeof(Nullable<>).MakeGenericType(runtimeType)).Invoke(null, [value])!;
            }
            else
            {
                got = ReadValueAnyway<object>();
            }
            return new(got, type, runtimeType);
        }
        public unsafe readonly T ReadValueAnyway<T>() => Unsafe.Read<T>((void*)value);
        public unsafe readonly void WriteValueAnyway<T>(T i) => Unsafe.Write((void*)value, i);
        public unsafe readonly void WriteStructAnyway(nint i, int size) => Unsafe.CopyBlock((void*)value, (void*)i, (uint)size);

        public unsafe readonly Span<T> ReadValueAsSpanAnyway<T>(int len) => new((void*)value, len);

        internal void WriteForFldThis(StackValue sv, uint s)
        {
            if (type is StackValueType.None)
            {
                Write(sv);
            }
            else if (type is StackValueType.Struct)
            {
                if (sv.type is StackValueType.Byref)
                {
                    RunnerFactory.Assert(sv.typeIf == runtimeType, "type mismatch");
                    Unsafe.CopyBlock((void*)value, (void*)*(nint*)(nint)sv.value!, s);
                }
                else
                {
                    RunnerFactory.Assert(sv.type is StackValueType.Struct, "type mismatch");
                    if (sv.value!.GetType() == runtimeType)
                    {
                        Write(sv);
                    }
                    else
                    {
                        RunnerFactory.Assert(sv.value is nint ptr, "type mismatch");
                        Unsafe.SkipInit(out ptr);
                        Unsafe.CopyBlock((void*)value, (void*)ptr, s);
                    }
                }
            }
            else if (type is StackValueType.Nullable)
            {
                var raw = typeof(Nullable<>).MakeGenericType(runtimeType);
                if (sv.type is StackValueType.Byref)
                {
                    RunnerFactory.Assert(sv.typeIf == raw, "type mismatch");
                    Unsafe.CopyBlock((void*)value, (void*)(nint)sv.value!, s);
                }
                else
                {
                    RunnerFactory.Assert(sv.type is StackValueType.Nullable, "type mismatch");
                    if (sv.value!.GetType() == runtimeType)
                    {
                        Write(sv);
                    }
                    else
                    {
                        RunnerFactory.Assert(sv.value is nint ptr, "type mismatch");
                        Unsafe.SkipInit(out ptr);
                        Unsafe.CopyBlock((void*)value, (void*)ptr, s);
                    }
                }
            }
            else if (type is StackValueType.Like)
            {
                nint at = 0;
                if (sv.type is StackValueType.Like)
                {
                    RunnerFactory.Assert(sv.value is nint p, "type mismatch");
                    RunnerFactory.Assert(sv.typeIf == runtimeType, "type mismatch");
                    Unsafe.SkipInit(out p);

                    at = p;
                }
                else if (sv.type is StackValueType.Struct)
                {
                    RunnerFactory.Assert(sv.TryReadAsInt64(false) is { } p, "type mismatch");
                    Unsafe.SkipInit(out p);
                    at = (nint)p;
                }
                RunnerFactory.Assert(at is not 0, "INTERNAL ERROR");
                Unsafe.CopyBlock((void*)value, (void*)at, s);
            }
            else
            {
                RunnerFactory.Assert(false, "INTERNAL ERROR");
            }
        }
    }
    internal abstract class LocalWriteHelperBase()
    {
        public abstract object? ReadNullableValueAnywayHelper(nint value);
        public abstract object ReadValueAnywayHelper(nint value);
        public abstract void WriteNullableAnywayHelper(nint value, object? i);
        public abstract void WriteValueAnywayHelper(nint value, object i);
    }
    internal unsafe class LocalWriteHelper<T>() : LocalWriteHelperBase where T : struct
    {
        public override object ReadValueAnywayHelper(nint value) => Unsafe.Read<T>((void*)value);
        public override object? ReadNullableValueAnywayHelper(nint value) => Unsafe.Read<T?>((void*)value);
        public override void WriteValueAnywayHelper(nint value, object i) => Unsafe.Write((void*)value, (T)i);
        public override void WriteNullableAnywayHelper(nint value, object? i) => Unsafe.Write((void*)value, (Nullable<T>)i);

    }
}
