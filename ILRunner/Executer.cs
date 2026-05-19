using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Collections.Generic;
using MonoMod.Cil;
using MonoMod.Utils;
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using static WritingMango.ILRunner.RunnerFactory;
using CallSite = Mono.Cecil.CallSite;

namespace WritingMango.ILRunner
{
    public delegate StackValue Executable(Span<StackValue> input, ILExecutionContext value);
    public delegate StackValue ManagedGetter(ILExecutionContext exec, StackValue self);
    public delegate StackValue ManagedRefer(ILExecutionContext exec, StackValue self);
    public delegate void ManagedSetter(StackValue self, StackValue value);

    public sealed record class TransformedFunctionPointer(nint Value, MethodBase raw);
    public sealed record class TransformedTypedFunctionPointer(Executable Call, MethodSignature raw);
    public sealed record class TransformedVirtualFunctionPointer(Func<object?, nint> Call, MethodBase raw);
    public sealed record class TransformedExecutable(Executable Call, MethodBase raw, MethodSignature rawSig);
    public sealed record class TransformedGetter(ManagedGetter Call, FieldInfo raw);
    public sealed record class TransformedSetter(ManagedSetter Call, FieldInfo raw);
    public sealed record class TransformedRefer(ManagedRefer Call, FieldInfo raw);

    public partial class RunnerFactory
    {
        internal ExceptionBlock[] exceptionBlocks = [];
        public IReadOnlyList<ExceptionBlock> ExceptionBlocksDefinition => exceptionBlocks;

        internal ResolvedInstruction[] instructions = null!;
        public IReadOnlyList<ResolvedInstruction> Instructions => instructions;

        internal List<(Type type, bool pinned)> GCVariable = [];
        internal unsafe void Parse(MethodDefinition _realTarget)
        {
            unsafe int indexof(Instruction? ins)
            {
                if (ins is null)
                {
                    return _realTarget.Body.Instructions.Count;
                }
                return _realTarget.Body.Instructions.IndexOf(ins);
            }

            var excB = _realTarget.Body.ExceptionHandlers.Select(e => new ExceptionBlock(indexof(e.TryStart), indexof(e.TryEnd), indexof(e.FilterStart), e.CatchType?.ResolveReflection(), indexof(e.HandlerStart), indexof(e.HandlerEnd), e.HandlerType).Verified())/*.Order()*/.ToArray();
            exceptionBlocks = excB;
            var excC =
                excB
                    .SelectMany((x, i) =>
                        (IEnumerable<(int from, int to, int src)>)[(x.TryFrom, x.TryToEx, i), (x.FilterStart ?? x.CatchFrom, x.CatchToEx, i)])
                    .OrderBy(c => (c.from, -c.to, c.src))
                    .ToArray();
            List<int> stacking = [];
            instructions = _realTarget.Body.Instructions.Select(x => new ResolvedInstruction(x.OpCode, x.Operand)).ToArray();
            Type? constrained = null;
            int exi = 0;
            for (int ind = 0; ind < instructions.Length; ind++)
            {
                ref var i = ref instructions[ind];
                while (stacking.Count > 0 && excC[stacking[^1]].to == ind)
                {
                    stacking.RemoveAt(stacking.Count - 1);
                }
                while (exi < excC.Length)
                {
                    ref var curC = ref excC[exi];
                    ref var curB = ref excB[curC.src];
                    if (curC.from != ind)
                    {
                        break;
                    }
                    if (curB.Root == -1)
                    {
                        curB.Root = curC.src;
                    }
                    if (stacking.Count > 0)
                    {
                        ref var prevC = ref excC[stacking[^1]];
                        ref var prevB = ref excB[prevC.src];
                        if (prevC.from == curC.from && prevC.to == curC.to)
                        {
                            prevB.Sibling = curC.src;
                            curB.Parent = prevB.Parent;
                            curB.Root = prevB.Root;
                            stacking[^1] = exi;
                        }
                        else
                        {
                            curB.Parent = prevC.src;
                            stacking.Add(exi);
                        }
                    }
                    else
                    {
                        stacking.Add(exi);
                    }
                    curB.Depth = stacking.Count - 1;
                    exi++;
                }
                do
                {
                    if (stacking.Count > 0)
                    {
                        var x = stacking[^1];
                        if (x > 0)
                        {
                            ref var curC = ref excC[x];
                            ref var prevC = ref excC[x - 1];

                            if (curC.from == prevC.from && curC.to == prevC.to)
                            {
                                stacking[^1]--;
                                continue;
                            }
                        }
                    }
                } while (false);
                if (stacking.Count > 0)
                {
                    i.exceptionState = excC[stacking[^1]].src;
                }
                if (i.Operand is Instruction ins)
                {
                    i.Operand = indexof(ins);
                }
                else if (i.Operand is ILLabel insl)
                {
                    i.Operand = indexof(insl.Target);
                }
                else if (i.Operand is Instruction?[] inss)
                {
                    i.Operand = inss.Select(ins => indexof(ins)).ToArray();
                }
                else if (i.Operand is ILLabel?[] insls)
                {
                    i.Operand = insls.Select(ins => indexof(ins?.Target)).ToArray();
                }
                else if (i.Operand is VariableReference v)
                {
                    i.Operand = v.Index;
                }
                else if (i.Operand is ParameterReference p)
                {
                    i.Operand = p.Index + (_realTarget.HasThis ? 1 : 0);
                }
                else if (i.Operand is GenericParameter g)
                {
                    throw new NotSupportedException("generic is not supported");
                }
                else if (i.Operand is MemberReference m)
                {
                    i.Operand = m.ResolveReflection();
                }
                if (i.OpCode.Code is Code.Constrained)
                {
                    constrained = (Type)i.Operand;
                }
                if (i.OpCode.Code is Code.Initobj or Code.Sizeof)
                {
                    i.extra = Helpers.SizeOf((Type)i.Operand);
                }
                if (i.Operand is short sh)
                {
                    i.Operand = (int)sh;
                }
                if (i.Operand is sbyte sb)
                {
                    i.Operand = (int)sb;
                }
                if (i.Operand is MethodBase mb)
                {
                    if (i.OpCode.Code is Code.Call or Code.Callvirt or Code.Newobj)
                    {
                        bool v = i.OpCode == OpCodes.Callvirt;
                        var ex = i.OpCode == OpCodes.Newobj ? RuntimeCtor(mb) : RuntimeCall(mb, v, constrained);
                        i.Operand = ex;
                        constrained = null;
                    }
                    else if (i.OpCode.Code is Code.Ldftn)
                    {
                        i.Operand = new TransformedFunctionPointer(mb.MethodHandle.GetFunctionPointer(), mb);
                    }
                    else if (i.OpCode.Code is Code.Ldvirtftn)
                    {
                        i.Operand = new TransformedVirtualFunctionPointer(Ldvftn(mb), mb);
                    }
                }

                if (i.Operand is FieldInfo f)
                {
                    i.Operand = i.OpCode.Code switch
                    {
                        Code.Ldfld or Code.Ldsfld => MakeGetter(f),
                        Code.Ldflda or Code.Ldsflda => MakeRefer(f),
                        Code.Stfld or Code.Stsfld => MakeSetter(f),
                        Code.Ldtoken => f,
                        _ => throw new NotImplementedException("i don't know"),
                    };
                }

                else if (i.OpCode == OpCodes.Calli)
                {
                    var oper = (CallSite)i.Operand;
                    i.Operand = CallSiteConvert(oper);
                }
            }
            ParameterDefinitions = Signature.Parameters.Select(item =>
                    Create(item, false)).ToArray();

            VariableDefinitions = _realTarget.Body.Variables.Select(item =>
                    Create(item.VariableType.ResolveReflection(), item.IsPinned)).ToArray();

            LocalValue Create(Type i, bool pinned = false)
            {
                LocalValue def = CreateLocalTemplate(i, pinned);
                GCVariable.Add((i, pinned));
                return def;
            }

        }
        static ConcurrentDictionary<Type, LocalWriteHelperBase> helpers = [];
        internal static LocalValue CreateLocalTemplate(Type i, bool pinned = false)
        {
            StackValueType type = StackValueType.None;
            int size = -1;
            if (i.IsEnum)
            {
                i = i.GetEnumUnderlyingType();
            }
            if (i.IsByRef && i.GetElementType() is { } t && t.IsByRefLike)
            {
                //i = typeof(nint);
                size = 8;
                type = StackValueType.Struct;
            }
            else if (i.IsPointer)
            {
                //i = typeof(nint);
                size = 8;
                type = StackValueType.Struct;
            }
            else if (i.IsByRef)
            {
                type = StackValueType.Byref;
                size = 8;
                i = i.GetElementType()!;
                if (i.IsEnum)
                {
                    i = i.GetEnumUnderlyingType();
                }
            }
            else if (i.IsByRefLike)
            {
                type = StackValueType.Like;
                size = Helpers.SizeOf(i);
            }
            else if (i.IsValueType)
            {
                if (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(Nullable<>))
                {
                    //size = Helpers.SizeOf(i);
                    type = StackValueType.Nullable;
                    i = i.GetGenericArguments()[0];
                }
                else
                {
                    //size = Helpers.SizeOf(i);
                    type = StackValueType.Struct;
                }
            }
            else if (pinned)
            {
                type = StackValueType.Pinned;
            }
            LocalWriteHelperBase? b = null;
            if (i.IsValueType && !i.IsByRefLike && type is StackValueType.Struct or StackValueType.Nullable)
            {
                b = helpers.GetOrAdd(i, static i => (LocalWriteHelperBase)Activator.CreateInstance(typeof(LocalWriteHelper<>).MakeGenericType(i))!);
            }
            var def = new LocalValue(0, type, i, (uint)size, b);
            return def;
        }

        public LocalValue[] VariableDefinitions = null!;
        public LocalValue[] ParameterDefinitions = null!;

        internal class AllocationRequiredException(Type t) : Exception
        {
            public Type T { get; } = t;
        }
        internal class FilterFailedException(Exception inner, int unwinding) : Exception("", inner)
        {
            public int Unwinding { get; } = unwinding;
        }
        internal class GoodThrowNotException(Exception inner, bool tevent) : Exception("", inner)
        {
            public bool TriggerEvent { get; } = tevent;
        }
    }
    public unsafe partial class ILExecutionContext
    {
        static internal MethodInfo Refl_Exec = typeof(ILExecutionContext).GetMethod(nameof(Execute), BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)!;
        static internal FieldInfo Refl_Ret = typeof(ILExecutionContext).GetField(nameof(ReturnAddr), BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)!;
        internal static FieldInfo Refl_Refs = typeof(ILExecutionContext).GetField(nameof(ReFS), BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)!;

        internal List<nint> ReFS = [];
        internal Dictionary<Type, (uint size, List<nint> refs)> NTFS = [];

        public List<StackValue> Stack = [];
        public LocalValue[] Variables;
        public LocalValue[] Arguments;
        public RunnerFactory Runner { get; }
        internal nint ReturnAddr;
        internal LocalValue ReturnEntry;

        public int ProgramCounter;

        internal List<nint> buffers = [];

        internal ExceptionBlock[] exBlocks;
        internal IReadOnlyList<ExceptionBlock>? RoexBlocks;

        public IReadOnlyList<ExceptionBlock> ExceptionBlocks
            => RoexBlocks is null ? (RoexBlocks = exBlocks.AsReadOnly()) : RoexBlocks;

        public HashSet<nint> allocatedNTFS = [];

        public ILExecutionContext(RunnerFactory runner)
        {
            Runner = runner;
            Variables = new LocalValue[Runner.VariableDefinitions.Length];
            Arguments = new LocalValue[Runner.ParameterDefinitions.Length];

            Runner.VariableDefinitions.CopyTo(Variables, 0);
            Runner.ParameterDefinitions.CopyTo(Arguments, 0);
            exBlocks = new ExceptionBlock[runner.exceptionBlocks.Length];
            Runner.exceptionBlocks.CopyTo(exBlocks);
        }
        internal void Deallocate(Type t, nint addr)
        {
            if (allocatedNTFS.Remove(addr))
            {
                NTFS[t].refs.Add(addr);
            }
        }
        internal nint Allocate(Type t)
        {
            return AllocateAndGetSize(t).addr;
        }

        internal (nint addr, uint size) AllocateAndGetSize(Type t)
        {
            if (!NTFS.TryGetValue(t, out var l) || l.refs is not { } ls || ls.Count <= 0)
            {
                throw new AllocationRequiredException(t);
            }
            var x = ls[^1];
            allocatedNTFS.Add(x);
            ls.RemoveAt(ls.Count - 1);
            return (x, l.size);
        }

        internal void Execute()
        {
            for (int j = 0; j < Arguments.Length; j++)
            {
                ref var c = ref Arguments[j];
                c = c.WithValue(ReFS[j]);
            }
            for (int j = 0; j < Variables.Length; j++)
            {
                ref var c = ref Variables[j];
                c = c.WithValue(ReFS[j + Arguments.Length]);
            }
            MethodEntry();
            ExecuteCore();
        }
        internal static MethodInfo Refl_AllocExec = typeof(ILExecutionContext).GetMethod(nameof(AllocExecute), BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)!;
        internal void AllocExecute(Type t, nint a, nint b, nint c, nint d, nint e, nint f, nint g, nint h, uint s)
        {
            ref var x = ref CollectionsMarshal.GetValueRefOrAddDefault(NTFS, t, out _);
            x.size = s;
            x.refs ??= [];
            var l = x.refs;
            l.Add(a);
            l.Add(b);
            l.Add(c);
            l.Add(d);
            l.Add(e);
            l.Add(f);
            l.Add(g);
            l.Add(h);
            ExecuteCore();
        }
        bool allocated = false;
        internal void ExecuteCore()
        {
            var i = Runner.instructions;
#pragma warning disable CS8500
            fixed (LocalValue* __ = Variables)
            fixed (LocalValue* ___ = Arguments)
            {
                while (ProgramCounter < i.Length && ProgramCounter >= 0)
                {
                    var next = i[ProgramCounter];
                    try
                    {
                        if (allocated)
                        {
                            allocated = false;
                        }
                        else
                        {
                            BeforeExecute(next);
                        }
                        ProgramCounter++;
                        Choose(next);
                        AfterExecute(next);
                    }
                    catch (AllocationRequiredException ex)
                    {
                        allocated = true;
                        ProgramCounter--;
                        GetReFSMaker(ex.T)(this);
                        return;
                    }
                    catch (Exception ex)
                    {
                        bool good = false;
                        bool trigger = true;
                        var curat = next.exceptionState;
                        if (ex is FilterFailedException exff)
                        {
                            curat = exBlocks[exff.Unwinding].SearchNext;
                            ex = exff.InnerException!;
                            good = true;
                            trigger = false;
                        }
                        if (ex is GoodThrowNotException inner)
                        {
                            ex = inner.InnerException!;
                            good = true;
                            trigger = inner.TriggerEvent;
                        }
                        if (trigger)
                        {
                            ExceptionThrown(ex);
                        }
                        Stack.Clear();
                        while (curat >= 0)
                        {
                            ref var cur = ref exBlocks[curat];
                            var rg = cur.Range;
                            if (rg.from <= ProgramCounter - 1 && ProgramCounter - 1 < rg.toex)
                            {
                                switch (cur.Type)
                                {
                                    case ExceptionHandlerType.Finally when cur.Trying:
                                    case ExceptionHandlerType.Fault when cur.Trying:
                                        ProgramCounter = cur.CatchFrom;
                                        cur.ExceptionUnwinding = ex;
                                        cur.Trying = false;
                                        goto good;
                                    case ExceptionHandlerType.Catch when cur.Trying:
                                        if (ex.GetType().IsAssignableTo(cur.CatchType))
                                        {
                                            cur.Trying = false;
                                            cur.ExceptionUnwinding = ex;
                                            ProgramCounter = cur.CatchFrom;
                                            Stack.Add(new(ex, StackValueType.None));
                                            goto good;
                                        }
                                        break;
                                    case ExceptionHandlerType.Filter when cur.Trying:
                                        cur.Trying = false;
                                        cur.Filtering = true;
                                        cur.ExceptionUnwinding = ex;
                                        ProgramCounter = cur.FilterStart!.Value;
                                        Stack.Add(new(ex, StackValueType.None));
                                        goto good;
                                    case ExceptionHandlerType.Filter when cur.Filtering:
                                        ex = cur.ExceptionUnwinding!;
                                        ProgramCounter = cur.TryFrom + 1;
                                        cur.Reset();
                                        break;
                                    case ExceptionHandlerType.Finally:
                                    case ExceptionHandlerType.Fault:
                                    case ExceptionHandlerType.Catch:
                                    case ExceptionHandlerType.Filter:
                                        cur.Reset();
                                        break;
                                }
                            }
                            if ((cur.Sibling ?? cur.Parent) is { } nextex)
                            {
                                curat = nextex;
                            }
                            else
                            {
                                break;
                            }
                        }
                        ExceptionUnhandled(ex);
                        Return();
                        if (good)
                        {
                            ExceptionDispatchInfo.Throw(ex);
                        }
                        else
                        {
                            throw;
                        }
                    good:;
                    }
                }
                StackValue ret = default;
                try
                {
                    if (ReturnAddr != 0)
                    {
                        ret = Pop();
                        ReturnEntry = CreateLocalTemplate(Runner.Signature.ReturnType).WithValue(ReturnAddr);
                        ReturnEntry.Write(ret);
                    }
                    Assert(Stack.Count == 0, "stack not empty");
                }
                finally
                {
                    MethodReturn(ret);
                    Return();
                }
            }
        }
        internal void Return()
        {
            ProgramCounter = 0;
            ReturnAddr = 0;
            Stack.Clear();
            foreach (ref var item in Arguments.AsSpan())
            {
                item = item.WithValue(0);
            }
            NTFS.Clear();
            ReFS.Clear();
            foreach (var i in buffers)
            {
                Marshal.FreeHGlobal(i);
            }
            buffers.Clear();
            Runner.ReturnContext(this);
        }
        internal DebuggerBase[] WorkingDebugger = null!;
        internal KeyValuePair<Func<ILExecutionContext, DebuggerBase>, int>[] WorkingDebuggerSrc = null!;
        internal void SyncDebugger()
        {
            WorkingDebuggerSrc = Runner.debuggers.OrderBy(x => x.Value).ToArray();
            WorkingDebugger = WorkingDebuggerSrc.Select(x => x.Key(this)).ToArray();
        }

    }

}
