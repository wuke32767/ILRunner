using Mono.Cecil;
using MonoMod.Utils;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace WritingMango.ILRunner
{
    public partial class RunnerFactory : IDisposable
    {
        /// <param name="reference">
        /// an unused static field.
        /// <br/>
        /// i would use MonoMod.Utils.DynamicReferenceManager.
        /// you can give me an alternative.
        /// </param>
        public RunnerFactory(MethodDefinition definition, FieldInfo? reference = null)
        {
            Definition = definition;
            Reference = reference;
            var ret = definition.ReturnType;
            var @params = definition.Parameters.Select(x => x.ParameterType);
            var np = definition.HasThis ? @params.Prepend(definition.DeclaringType) : @params;
            Signature = new(
            ret.ResolveReflection(),
            np.Select(x => x.ResolveReflection())
                );
            Parse(definition);
            FakeEntry = BuildEntry();
        }
        internal static MethodSignature ExecutableSignature = new(typeof(Executable).GetMethod("Invoke")!, true);
        /// <summary>
        /// entry point.
        /// </summary>
        public MethodInfo FakeEntry { get; }
        public MethodSignature Signature { get; }
        public FieldInfo? Reference { get; }

        internal MethodDefinition Definition;

        internal ConcurrentDictionary<int, List<ILExecutionContext>> Executings = [];

        internal ConcurrentBag<ILExecutionContext> paramsCache = [];
        static internal MethodInfo Refl_GetContext = typeof(RunnerFactory).GetMethod(nameof(GetContext), BindingFlags.Instance | BindingFlags.NonPublic)!;
        internal ILExecutionContext GetContext()
        {
            ILExecutionContext GetContext2()
            {
                if (paramsCache.TryTake(out var ret))
                {
                    return ret;
                }
                return new(this);
            }
            var f = GetContext2();
            f.SyncDebugger();
            f.Preparing();
            var add = Executings.GetOrAdd(Environment.CurrentManagedThreadId, _ => []);
            if (add.Count > 0)
            {
                add[^1].OnStacking(f);
            }
            add.Add(f);
            return f;
        }
        internal void ReturnContext(ILExecutionContext ret)
        {
            var frs = Executings[Environment.CurrentManagedThreadId];
            Assert(frs.Last() == ret, "stack frame does not match");

            frs.RemoveAt(frs.Count - 1);
            if (paramsCache.Count > 3)
            {
                return;
            }
            paramsCache.Add(ret);
        }
        public void Dispose()
        {
            dataScope?.Dispose();
        }

        internal static T AsserT<T>(string? msg = null)
        {
            Assert(false, msg);
            return default!;
        }
        public static void Assert([DoesNotReturnIf(false)] bool @true, string? msg = null)
        {
            if (@true != true)
            {
                throw new InvalidProgramException(msg);
            }
        }

        internal ConcurrentDictionary<Func<ILExecutionContext, DebuggerBase>, int> debuggers = [];
        internal int debuggerVersion;
        /// <summary>
        /// Register new debugger.
        /// Won't affect currently running method.
        /// </summary>
        public void AddDebugger(Func<ILExecutionContext, DebuggerBase> debugger)
        {
            Interlocked.Increment(ref debuggerVersion);
            debuggers[debugger] = debuggerVersion;
        }
        /// <summary>
        /// Unregister debugger.
        /// Won't affect currently running method.
        /// </summary>
        public void RemoveDebugger(Func<ILExecutionContext, DebuggerBase> debugger)
        {
            debuggers.Remove(debugger, out _);
        }
    }
}
