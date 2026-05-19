using Mono.Cecil.Cil;
using System.Diagnostics.CodeAnalysis;

namespace WritingMango.ILRunner
{
    /// <summary>
    /// For Br* instruction, operand is index of target instruction.
    /// For Switch instruction, operand is index of target instructions (in array).
    /// For Arg instruction, operand is index of argument.
    /// For LocalVar instruction, operand is index of local variable.
    /// For Call and Callvirt instruction, operand is <see cref="TransformedExecutable"/> .
    /// For Newobj instruction, operand is <see cref="TransformedExecutable"/> .
    /// For Calli instruction, operand is <see cref="TransformedTypedFunctionPointer"/> .
    /// For Ldftn instruction, operand is <see cref="TransformedFunctionPointer"/> .
    /// For Ldvirtftn instruction, operand is <see cref="TransformedVirtualFunctionPointer"/>.
    /// For Field instruction, operand is <see cref="TransformedGetter"/>, <see cref="TransformedSetter"/> and <see cref="TransformedRefer"/> .
    /// If operand is short or byte, it has been converted to int.
    /// </summary>
    /// <param name="exceptionState">index of the most recent exception handler.</param>
    /// <param name="extra">internal use</param>
    public record struct ResolvedInstruction(OpCode OpCode, [MaybeNull] object Operand, int exceptionState = -1, nint extra = 0);

    public record struct ExceptionBlock(int TryFrom, int TryToEx, int? FilterStart, Type? CatchType, int CatchFrom, int CatchToEx, ExceptionHandlerType Type)
    {
        /// <summary>
        /// Exception Unwinding
        /// </summary>
        public Exception? ExceptionUnwinding { get; set; } = null;
        /// <summary>
        /// For Finally. Program Counter Unwinding
        /// </summary>
        public int? PCUnwinding { get; set; } = null;
        public bool Trying { get; set; } = true;
        public bool Filtering { get; set; } = false;
        /// <summary>
        /// Containing Exception Block (First)
        /// </summary>
        public int? Parent { get; set; } = null;
        /// <summary>
        /// For Same Try Range, Next
        /// </summary>
        public int? Sibling { get; set; } = null;

        public int SearchNext => Sibling ?? Parent ?? -1;
        /// <summary>
        /// For Same Try Range, First
        /// </summary>
        public int Root { get; set; } = -1;
        public int Depth { get; set; } = -1;
        public readonly (int from, int toex) Range => Trying ? (TryFrom, TryToEx) : Filtering ? (FilterStart!.Value, CatchFrom) : (CatchFrom, CatchToEx);
        public ExceptionBlock(int a) : this(a, 0, null, null, 0, 0, default) { }
        public ExceptionBlock Verified()
        {
            var f = this;
            if (Type is ExceptionHandlerType.Catch)
            {
                f.CatchType ??= typeof(Exception);
                f.FilterStart = null;
            }
            else if (Type is ExceptionHandlerType.Filter)
            {
                f.CatchType = null;
            }
            else
            {
                f.CatchType = null;
                f.FilterStart = null;
            }
            return f;
        }
        internal void Reset()
        {
            ExceptionUnwinding = null;
            PCUnwinding = null;
            Trying = true;
            Filtering = false;
        }
    }

}
