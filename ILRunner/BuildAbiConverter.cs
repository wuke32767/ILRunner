using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;
using MonoMod.Cil;
using MonoMod.Utils;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace WritingMango.ILRunner
{
    public unsafe partial class ILExecutionContext
    {
        static Action<ILExecutionContext> GetReFSMaker(Type t)
        {
            if (!ReFSMaker.TryGetValue(t, out var f))
            {
                f = ReFSMaker[t] = ReFSMakerMaker(t);
            }
            return f;
        }
        static ConcurrentDictionary<Type, Action<ILExecutionContext>> ReFSMaker = [];

        static Action<ILExecutionContext> ReFSMakerMaker(Type t)
        {
            using DynamicMethodDefinition dmd = new("ReFSMaker", null, [typeof(ILExecutionContext)]);
            using ILContext il = new(dmd.Definition);
            ILCursor ic = new(il);
            ic.EmitLdarg0();
            ic.EmitLdtoken(t);
            ic.EmitDelegate(Type.GetTypeFromHandle);
            for (int i = 0; i < 8; i++)
            {
                var loc = il.CreateLocalBackport(t);
                ic.EmitLdloca(loc);
            }
            if (t.IsByRef)
            {
                ic.EmitLdcI4(sizeof(nint));
            }
            else
            {
                ic.EmitSizeof(t);
            }
            ic.EmitCall(Refl_AllocExec);
            ic.EmitDelegate(RunnerFactory.NeverTailCall);
            ic.EmitRet();
            return dmd.Generate().CreateDelegate<Action<ILExecutionContext>>();
        }
    }
    public partial class RunnerFactory
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void NeverTailCall()
        {
        }

        internal DataScope<DynamicReferenceCell>? dataScope;
        internal static MethodInfo Refl_Listnint_Add = typeof(List<nint>).GetMethod(nameof(List<nint>.Add))!;
        internal static MethodInfo Refl_Listnint_Item = typeof(List<nint>).GetMethod("get_Item")!;
        internal MethodInfo BuildEntry()
        {
            using DynamicMethodDefinition dmd = Signature.CreateDmd("AbiConverter.Entry");
            using ILContext il = new(dmd.Definition);
            ILCursor ic = new(il);
            foreach (var item in dmd.Definition.Parameters)
            {
                item.Name = "unnamed " + item.ParameterType.ToString();
            }
            il.Body.Variables.Add(new(il.Import(typeof(ILExecutionContext))));
            if (Reference == null)
            {
                dataScope = ic.EmitNewTypedReference(this, out _);
            }
            else
            {
                Reference.SetValue(null, this);
                ic.Emit(OpCodes.Ldsfld, Reference);
            }
            ic.EmitCall(Refl_GetContext);
            ic.EmitStloc0();

            foreach (var i in GCVariable)
            {
                var t = il.Import(i.type);
                if (i.pinned)
                {
                    t = t.MakePinnedType();
                }
                var v = new VariableDefinition(t);
                il.Body.Variables.Add(v);
                ic.EmitLdloc0();
                ic.EmitLdfld(ILExecutionContext.Refl_Refs);
                ic.EmitLdloca(v);
                ic.EmitCallvirt(Refl_Listnint_Add);
            }
            VariableDefinition retHolder = null!;
            if (Signature.ReturnType != typeof(void))
            {
                ic.EmitLdloc0();
                retHolder = new(il.Import(Signature.ReturnType));
                il.Body.Variables.Add(retHolder);
                ic.EmitLdloca(retHolder);
                ic.EmitConvI();
                ic.EmitStfld(ILExecutionContext.Refl_Ret);
            }
            foreach (var (x, i) in Signature.Parameters.Select((x, i) => (x, i)))
            {
                ic.EmitLdloca(i + 1);
                ic.EmitLdarg(i);
                if (x.IsByRef)
                {
                    ic.EmitStobj(typeof(nint));
                }
                else
                {
                    ic.EmitStobj(x);
                }
            }
            ic.EmitLdloc0();

            ic.EmitCallvirt(ILExecutionContext.Refl_Exec);
            if (Signature.ReturnType != typeof(void))
            {
                ic.EmitLdloc(retHolder);
            }
            ic.EmitDelegate(NeverTailCall);
            ic.EmitRet();
            return dmd.Generate();
        }


        static MethodInfo Refl_Spanobj_Item = typeof(Span<object>).GetMethod("get_Item")!;

        partial class Converter
        {
            public List<LocalValue> args = null!;
            public LocalValue ret;
            public void Load(int at, Span<StackValue> value, nint to)
            {
                var v = args[at].WithValue(to);
                v.Write(value[at]);
            }
            public nint Alloc(ILExecutionContext exec)
            {
                return ret.AllocForCopy(exec);
            }
            public StackValue Return(nint loc, nint to)
            {
                var v = ret.WithValue(loc);
                return v.Copy(to);
            }
            public static MethodInfo Refl_Alloc = typeof(Converter).GetMethod(nameof(Alloc))!;
            public static MethodInfo Refl_Load = typeof(Converter).GetMethod(nameof(Load))!;
            public static MethodInfo Refl_Return = typeof(Converter).GetMethod(nameof(Return))!;
        }

        static ConcurrentDictionary<(MethodBase, bool, Type?), TransformedExecutable> exec = [];
        unsafe internal static TransformedExecutable RuntimeCall(MethodBase method, bool virt, Type? constrained)
        {
            Assert(virt || constrained is null, "constrained call is not valid");
            if (!exec.TryGetValue((method, virt, constrained), out var r))
            {
                r = exec[(method, virt, constrained)] = _RuntimeCall(method, virt, constrained);
            }
            return r;
            unsafe static TransformedExecutable _RuntimeCall(MethodBase method, bool virt, Type? c)
            {
                bool isc = c is { };
                var sig = MethodSignature.ForMethod(method, false);
                var self = new Converter
                {
                    args = []
                };
                using DynamicMethodDefinition dmd = ExecutableSignature.CreateDmd("AbiConverter.RuntimeCall");
                using ILContext il = new(dmd.Definition);
                il.Method.Parameters.Insert(0, new(il.Import(typeof(Converter))));
                ILCursor ic = new(il);
                var ret = il.CreateLocalBackport<nint>();
                if (sig.ReturnType != typeof(void))
                {
                    self.ret = CreateLocalTemplate(sig.ReturnType);
                    ic.EmitLdarg0();
                    ic.EmitLdarg2();
                    ic.EmitCall(Converter.Refl_Alloc);
                    ic.EmitStloc(ret);
                }
                foreach (var (_x, i) in sig.Parameters.Select((x, i) => (x, i)))
                {
                    var x = _x;
                    if (i == 0 && isc && !x.IsByRef)
                    {
                        x = x.MakeByRefType();
                    }
                    self.args.Add(CreateLocalTemplate(x));
                    VariableDefinition vars = new(il.Import(x));
                    il.Body.Variables.Add(vars);
                    ic.EmitLdarg0();
                    ic.EmitLdcI4(i);
                    ic.EmitLdarg1();
                    ic.EmitLdloca(vars);
                    ic.EmitCall(Converter.Refl_Load);
                    ic.EmitLdloc(vars);
                }
                if (isc)
                {
                    ic.EmitConstrained(c!);
                }
                ic.Emit(virt ? OpCodes.Callvirt : OpCodes.Call, method);
                if (sig.ReturnType != typeof(void))
                {
                    VariableDefinition retvars = new(il.Import(sig.ReturnType));
                    il.Body.Variables.Add(retvars);
                    ic.EmitStloc(retvars);

                    ic.EmitLdarg0();
                    ic.EmitLdloca(retvars);
                    ic.EmitLdloc(ret);
                    ic.EmitCall(Converter.Refl_Return);
                }
                else
                {
                    VariableDefinition retvars = new(il.Import(typeof(StackValue)));
                    il.Body.Variables.Add(retvars);
                    ic.EmitLdloc(retvars);
                }
                ic.EmitRet();
                return new(dmd.Generate().CreateDelegate<Executable>(self), method, sig);
            }
        }
        static ConcurrentDictionary<MethodBase, TransformedExecutable> exector = [];
        unsafe internal static TransformedExecutable RuntimeCtor(MethodBase method)
        {
            if (!exector.TryGetValue((method), out var r))
            {
                r = exector[(method)] = _RuntimeCall(method);
            }
            return r;
            unsafe static TransformedExecutable _RuntimeCall(MethodBase method)
            {
                var sig = MethodSignature.ForMethod(method, true);
                var self = new Converter
                {
                    args = []
                };
                using DynamicMethodDefinition dmd = ExecutableSignature.CreateDmd("AbiConverter.RuntimeNewobj");
                using ILContext il = new(dmd.Definition);
                il.Method.Parameters.Insert(0, new(il.Import(typeof(Converter))));
                ILCursor ic = new(il);
                var ret = il.CreateLocalBackport<nint>();
                self.ret = CreateLocalTemplate(method.DeclaringType!);
                ic.EmitLdarg0();
                ic.EmitLdarg2();
                ic.EmitCall(Converter.Refl_Alloc);
                ic.EmitStloc(ret);

                foreach (var (x, i) in sig.Parameters.Select((x, i) => (x, i)))
                {
                    self.args.Add(CreateLocalTemplate(x));
                    VariableDefinition vars = new(il.Import(x));
                    il.Body.Variables.Add(vars);
                    ic.EmitLdarg0();
                    ic.EmitLdcI4(i);
                    ic.EmitLdarg1();
                    ic.EmitLdloca(vars);
                    ic.EmitCall(Converter.Refl_Load);
                    ic.EmitLdloc(vars);
                }
                ic.EmitNewobj(method);
                var retvars = il.CreateLocalBackport(method.DeclaringType!);
                il.Body.Variables.Add(retvars);
                ic.EmitStloc(retvars);

                ic.EmitLdarg0();
                ic.EmitLdloca(retvars);
                ic.EmitLdloc(ret);
                ic.EmitCall(Converter.Refl_Return);
                ic.EmitRet();
                return new(dmd.Generate().CreateDelegate<Executable>(self), method, sig);
            }
        }

        partial class Converter
        {
            public LocalValue arg;
            public LocalValue arg2;
            public void Load1(StackValue value, nint to)
            {
                var v = arg.WithValue(to);
                v.Write(value);
            }
            public void Load1p(StackValue value, nint to, uint size)
            {
                var v = arg.WithValue(to);
                v.WriteForFldThis(value, size);
            }
            public void Load2(StackValue value, nint to)
            {
                var v = arg2.WithValue(to);
                v.Write(value);
            }
            public StackValue AllocReturn(nint loc, ILExecutionContext to)
            {
                var v = ret.WithValue(loc);
                return v.Copyful(to);
            }
            public static MethodInfo Refl_Load1 = typeof(Converter).GetMethod(nameof(Load1))!;
            public static MethodInfo Refl_Load1p = typeof(Converter).GetMethod(nameof(Load1p))!;
            public static MethodInfo Refl_Load2 = typeof(Converter).GetMethod(nameof(Load2))!;
            public static MethodInfo Refl_AR = typeof(Converter).GetMethod(nameof(AllocReturn))!;
        }
        internal static ConcurrentDictionary<FieldInfo, TransformedGetter> getter = [];
        unsafe static internal TransformedGetter MakeGetter(FieldInfo field)
        {
            if (!getter.TryGetValue(field, out var ff))
            {
                using DynamicMethodDefinition dmd = new("", typeof(StackValue),
                    [typeof(Converter), typeof(ILExecutionContext), typeof(StackValue)]);
                using ILContext il = new(dmd.Definition);
                ILCursor ic = new(il);
                Converter self = new();
                if (field.IsStatic)
                {
                    ic.EmitLdsfld(field);
                }
                else
                {
                    var selftype = field.DeclaringType!;
                    VariableDefinition typed = il.CreateLocalBackport(selftype);
                    self.arg = CreateLocalTemplate(selftype);
                    ic.EmitLdarg0();
                    ic.EmitLdarg2();
                    ic.EmitLdloca(typed);
                    ic.EmitSizeof(selftype);
                    ic.EmitCall(Converter.Refl_Load1p);
                    ic.EmitLdloc(typed);
                    ic.EmitLdfld(field);
                }
                var f2 = il.CreateLocalBackport(field.FieldType!);
                ic.EmitStloc(f2);
                self.ret = CreateLocalTemplate(field.FieldType!);

                ic.EmitLdarg0();
                ic.EmitLdloca(f2);
                ic.EmitLdarg1();
                ic.EmitCall(Converter.Refl_AR);
                ic.EmitRet();
                getter[field] = ff = new(dmd.Generate().CreateDelegate<ManagedGetter>(self), field);
            }
            return ff;
        }
        internal static ConcurrentDictionary<FieldInfo, TransformedSetter> setter = [];
        unsafe static internal TransformedSetter MakeSetter(FieldInfo field)
        {
            if (!setter.TryGetValue(field, out var ff))
            {
                using DynamicMethodDefinition dmd = new("", null,
                    [typeof(Converter), typeof(StackValue), typeof(StackValue)]);
                using ILContext il = new(dmd.Definition);
                ILCursor ic = new(il);
                Converter self = new();
                if (!field.IsStatic)
                {
                    var selftype = field.DeclaringType!;
                    if (selftype.IsValueType)
                    {
                        selftype = selftype.MakeByRefType();
                    }

                    var typed = il.CreateLocalBackport(selftype);
                    self.arg = CreateLocalTemplate(selftype);
                    ic.EmitLdarg0();
                    ic.EmitLdarg1();
                    ic.EmitLdloca(typed);
                    ic.EmitCall(Converter.Refl_Load1);
                    ic.EmitLdloc(typed);
                }

                var f2 = il.CreateLocalBackport(field.FieldType!);
                self.arg2 = CreateLocalTemplate(field.FieldType!);
                ic.EmitLdarg0();
                ic.EmitLdarg2();
                ic.EmitLdloca(f2);
                ic.EmitCall(Converter.Refl_Load2);
                ic.EmitLdloc(f2);
                if (field.IsStatic)
                {
                    ic.EmitStsfld(field);
                }
                else
                {
                    ic.EmitStfld(field);
                }

                ic.EmitRet();
                setter[field] = ff = new(dmd.Generate().CreateDelegate<ManagedSetter>(self), field);
            }
            return ff;
        }
        internal static ConcurrentDictionary<FieldInfo, TransformedRefer> refer = [];
        unsafe static internal TransformedRefer MakeRefer(FieldInfo field)
        {
            if (!refer.TryGetValue(field, out var ff))
            {
                using DynamicMethodDefinition dmd = new("", typeof(StackValue),
                    [typeof(Converter), typeof(ILExecutionContext), typeof(StackValue),]);
                using ILContext il = new(dmd.Definition);
                ILCursor ic = new(il);
                Converter self = new();
                VariableDefinition typed = null!;
                if (!field.IsStatic)
                {
                    var selftype = field.DeclaringType!;
                    if (selftype.IsValueType)
                    {
                        selftype = selftype.MakeByRefType();
                    }

                    typed = il.CreateLocalBackport(selftype);
                    self.arg = CreateLocalTemplate(selftype);
                    ic.EmitLdarg0();
                    ic.EmitLdarg2();
                    ic.EmitLdloca(typed);
                    ic.EmitCall(Converter.Refl_Load1);
                    ic.EmitLdloc(typed);
                    ic.EmitLdflda(field);
                }
                else
                {
                    ic.EmitLdsflda(field);
                }
                Type type = field.FieldType!.MakeByRefType();
                var f2 = il.CreateLocalBackport(type);
                ic.EmitStloc(f2);
                self.ret = CreateLocalTemplate(type);

                ic.EmitLdarg0();
                ic.EmitLdloca(f2);
                ic.EmitLdarg1();
                ic.EmitCall(Converter.Refl_AR);
                ic.EmitRet();
                refer[field] = ff = new(dmd.Generate().CreateDelegate<ManagedRefer>(self), field);
            }
            return ff;
        }

        static ConcurrentDictionary<MethodBase, Func<object?, nint>> ldvf = [];
        internal static Func<object?, nint> Ldvftn(MethodBase m)
        {
            if (!ldvf.TryGetValue(m, out var p))
            {
                using DynamicMethodDefinition dmd = new("", typeof(nint), [typeof(object)]);
                using ILContext il = new(dmd.Definition);
                ILCursor ic = new(il);
                ic.EmitLdarg0();
                ic.EmitLdvirtftn(m);
                ic.EmitRet();
                ldvf[m] = p = dmd.Generate().CreateDelegate<Func<object?, nint>>();
            }
            return p;
        }

        static ConditionalWeakTable<MethodSignature, TransformedTypedFunctionPointer> callsite = [];
        internal static TransformedTypedFunctionPointer CallSiteConvert(Mono.Cecil.CallSite m)
        {
            var ps = m.Parameters.Select(x => x.ParameterType.ResolveReflection()).Prepend(typeof(nint)).ToArray();
            var r = m.ReturnType.ResolveReflection();
            var sig = new MethodSignature(r, ps);
            if (!callsite.TryGetValue(sig, out var p))
            {
                var self = new Converter
                {
                    args = []
                };
                using DynamicMethodDefinition dmd = ExecutableSignature.CreateDmd("AbiConverter.RuntimeCall");
                using ILContext il = new(dmd.Definition);
                il.Method.Parameters.Insert(0, new(il.Import(typeof(Converter))));
                ILCursor ic = new(il);
                var ret = il.CreateLocalBackport<nint>();
                if (sig.ReturnType != typeof(void))
                {
                    self.ret = CreateLocalTemplate(sig.ReturnType);
                    ic.EmitLdarg0();
                    ic.EmitLdarg2();
                    ic.EmitCall(Converter.Refl_Alloc);
                    ic.EmitStloc(ret);
                }
                foreach (var (x, i) in sig.Parameters.Select((x, i) => (x, i)))
                {
                    self.args.Add(CreateLocalTemplate(x));
                    VariableDefinition vars = new(il.Import(x));
                    il.Body.Variables.Add(vars);
                    ic.EmitLdarg0();
                    ic.EmitLdcI4(i);
                    ic.EmitLdarg1();
                    ic.EmitLdloca(vars);
                    ic.EmitCall(Converter.Refl_Load);
                    ic.EmitLdloc(vars);
                }
                ic.EmitCalli(m);
                if (sig.ReturnType != typeof(void))
                {
                    VariableDefinition retvars = new(il.Import(sig.ReturnType));
                    il.Body.Variables.Add(retvars);
                    ic.EmitStloc(retvars);

                    ic.EmitLdarg0();
                    ic.EmitLdloca(retvars);
                    ic.EmitLdloc(ret);
                    ic.EmitCall(Converter.Refl_Return);
                }
                else
                {
                    VariableDefinition retvars = new(il.Import(typeof(StackValue)));
                    il.Body.Variables.Add(retvars);
                    ic.EmitLdloc(retvars);
                }
                ic.EmitRet();

                callsite.Add(sig, p = new(dmd.Generate().CreateDelegate<Executable>(self), sig));
            }
            return p;
        }

    }
}
