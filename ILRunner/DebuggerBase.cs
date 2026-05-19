using Mono.Cecil.Cil;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace WritingMango.ILRunner
{
    /// <summary>
    /// will be reused.
    /// <br/>
    /// For lifecycle management,
    /// <br/>
    /// Listen to <see cref="DebuggerBase.Preparing"/> OR <see cref="RunnerFactory.AddDebugger"/> for creation,
    /// <br/>
    /// <see cref="DebuggerBase.MethodReturn"/> AND <see cref="DebuggerBase.ExceptionUnhandled"/> for destroy.
    /// </summary>
    partial class ILExecutionContext
    {
        internal protected virtual void Preparing()
        {
            foreach (var item in WorkingDebugger)
            {
                try
                {
                    item.Preparing(this);
                }
                catch (Exception ex)
                {
                    try
                    {
                        item.MYSELF(ex);
                    }
                    catch { }
                }
            }
        }
        internal protected virtual void OnStacking(ILExecutionContext cur)
        {
            var j = 0;

            for (var i = 0; i < WorkingDebugger.Length && j < cur.WorkingDebugger.Length;)
            {
                var x = WorkingDebuggerSrc[i].Value.CompareTo(cur.WorkingDebuggerSrc[j].Value);
                if (x == 0)
                {
                    var item = WorkingDebugger[i];
                    try
                    {
                        item.OnStacking(this, cur, cur.WorkingDebugger[j]);
                    }
                    catch (Exception ex)
                    {
                        try
                        {
                            item.MYSELF(ex);
                        }
                        catch { }
                    }
                    i++;
                    j++;
                }
                else if (x > 0)
                {
                    j++;
                }
                else
                {
                    i++;
                }
            }
        }
        internal protected virtual void ExceptionUnhandled(Exception cur)
        {
            foreach (var item in WorkingDebugger)
            {
                try
                {
                    item.ExceptionUnhandled(this, cur);
                }
                catch (Exception ex)
                {
                    try
                    {
                        item.MYSELF(ex);
                    }
                    catch { }
                }
            }
        }
        internal protected virtual void MethodReturn(StackValue cur)
        {
            foreach (var item in WorkingDebugger)
            {
                try
                {
                    item.MethodReturn(this, cur);
                }
                catch (Exception ex)
                {
                    try
                    {
                        item.MYSELF(ex);
                    }
                    catch { }
                }
            }
        }
        internal protected virtual void MethodEntry()
        {
            foreach (var item in WorkingDebugger)
            {
                try
                {
                    item.MethodEntry(this);
                }
                catch (Exception ex)
                {
                    try
                    {
                        item.MYSELF(ex);
                    }
                    catch { }
                }
            }
        }
        internal protected virtual void BeforeExecute(ResolvedInstruction cur)
        {
            foreach (var item in WorkingDebugger)
            {
                try
                {
                    item.BeforeExecute(this, cur);
                }
                catch (Exception ex)
                {
                    try
                    {
                        item.MYSELF(ex);
                    }
                    catch { }
                }
            }
        }
        internal protected virtual void AfterExecute(ResolvedInstruction cur)
        {
            foreach (var item in WorkingDebugger)
            {
                try
                {
                    item.AfterExecute(this, cur);
                }
                catch (Exception ex)
                {
                    try
                    {
                        item.MYSELF(ex);
                    }
                    catch { }
                }
            }
        }
        internal protected virtual void ExceptionThrown(Exception cur)
        {
            foreach (var item in WorkingDebugger)
            {
                try
                {
                    item.ExceptionTriggered(this, cur);
                }
                catch (Exception ex)
                {
                    try
                    {
                        item.MYSELF(ex);
                    }
                    catch { }
                }
            }
        }
        internal protected virtual void DebuggerBreak()
        {
            foreach (var item in WorkingDebugger)
            {
                try
                {
                    item.Break(this);
                }
                catch (Exception ex)
                {
                    try
                    {
                        item.MYSELF(ex);
                    }
                    catch { }
                }
            }
        }
    }
    public class DebuggerBase
    {
        /// <summary>
        /// Called immediately after the registered create function.
        /// It's here for API consistency.
        /// </summary>
        internal protected virtual void Preparing(ILExecutionContext context)
        {
        }
        /// <summary>
        /// The code you are debugging is calling itself
        /// <br/>
        /// called right after <seealso cref="Preparing"/> and before <seealso cref="MethodEntry"/> 
        /// </summary>
        internal protected virtual void OnStacking(ILExecutionContext context, ILExecutionContext callee, DebuggerBase other)
        {
        }
        /// <summary>
        /// Before method returns expectedly.
        /// <br/>
        /// this and <seealso cref="MethodReturn"/> are the finalizer.
        /// </summary>
        internal protected virtual void ExceptionUnhandled(ILExecutionContext context, Exception ex)
        {
        }
        /// <summary>
        /// Before method returns unexpectedly.
        /// <br/>
        /// this and <seealso cref="ExceptionUnhandled"/> are the finalizer.
        /// </summary>
        internal protected virtual void MethodReturn(ILExecutionContext context, StackValue value)
        {
        }
        /// <summary>
        /// At the entry point.
        /// called before <see cref="BeforeExecute"/>
        /// </summary>
        internal protected virtual void MethodEntry(ILExecutionContext context)
        {
        }
        /// <summary>
        /// Before executing any instruction.
        /// at the point, cur.Index == context.ProgramCounter.
        /// </summary>
        internal protected virtual void BeforeExecute(ILExecutionContext context, ResolvedInstruction cur)
        {
        }
        /// <summary>
        /// After executing any instruction.
        /// If it does not throw.
        /// Sometimes won't be triggered by several exception-related instructions.
        /// <br/>
        /// at the point, anything has been done.
        /// </summary>
        internal protected virtual void AfterExecute(ILExecutionContext context, ResolvedInstruction cur)
        {
        }
        /// <summary>
        /// Debugging code has thrown an exception.
        /// Including rethrows.
        /// </summary>
        internal protected virtual void ExceptionTriggered(ILExecutionContext context, Exception cur)
        {
        }
        /// <summary>
        /// Triggered when executing Debug instruction.
        /// </summary>
        internal protected virtual void Break(ILExecutionContext context)
        {
        }
        /// <summary>
        /// your debugger throws an exception.
        /// </summary>
        internal protected virtual void MYSELF(Exception cur)
        {
        }
    }
}
