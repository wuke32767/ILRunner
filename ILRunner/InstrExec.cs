using Mono.Cecil.Cil;
using MonoMod.Utils;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.ConstrainedExecution;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;
using static WritingMango.ILRunner.RunnerFactory;

namespace WritingMango.ILRunner
{

    public unsafe partial class ILExecutionContext
    {
        internal unsafe void Choose(ResolvedInstruction instr)
        {
            var c = instr.OpCode.Code;
            switch (c)
            {
                case Code.Nop:
                    {
                        break;
                    }
                case Code.Break:
                    {
                        DebuggerBreak();
                        break;
                    }
                case Code.Ldarg_0:
                case Code.Ldarg_1:
                case Code.Ldarg_2:
                case Code.Ldarg_3:
                case Code.Ldarg_S:
                case Code.Ldarg:
                    {
                        var at = c switch
                        {
                            Code.Ldarg_0 => 0,
                            Code.Ldarg_1 => 1,
                            Code.Ldarg_2 => 2,
                            Code.Ldarg_3 => 3,
                            _ => (int)instr.Operand,
                        };
                        Stack.Add(Arguments[at].Copyful(this));
                        break;
                    }
                case Code.Ldarga_S:
                case Code.Ldarga:
                    {
                        var at = (int)instr.Operand;
                        var def = Arguments[at].Ref();
                        Stack.Add(def);
                        break;
                    }
                case Code.Ldloc_0:
                case Code.Ldloc_1:
                case Code.Ldloc_2:
                case Code.Ldloc_3:
                case Code.Ldloc:
                case Code.Ldloc_S:
                    {
                        var at = c switch
                        {
                            Code.Ldloc_0 => 0,
                            Code.Ldloc_1 => 1,
                            Code.Ldloc_2 => 2,
                            Code.Ldloc_3 => 3,
                            _ => (int)instr.Operand,
                        };
                        Stack.Add(Variables[at].Copyful(this));
                        break;
                    }
                case Code.Ldloca_S:
                case Code.Ldloca:
                    {
                        var at = (int)instr.Operand;
                        var def = Variables[at].Ref();
                        Stack.Add(def);
                        break;
                    }
                case Code.Stloc_0:
                case Code.Stloc_1:
                case Code.Stloc_2:
                case Code.Stloc_3:
                case Code.Stloc_S:
                case Code.Stloc:
                    {
                        var at = c switch
                        {
                            Code.Stloc_0 => 0,
                            Code.Stloc_1 => 1,
                            Code.Stloc_2 => 2,
                            Code.Stloc_3 => 3,
                            _ => (int)instr.Operand,
                        };
                        Variables[at].Write(Pop());
                        break;
                    }
                case Code.Starg_S:
                case Code.Starg:
                    {
                        var at = (int)instr.Operand;
                        Arguments[at].Write(Pop());
                        break;
                    }
                case Code.Ldnull:
                    {
                        Stack.Add(new(null, StackValueType.None));
                        break;
                    }
                case Code.Ldc_I4_M1:
                case Code.Ldc_I4_0:
                case Code.Ldc_I4_1:
                case Code.Ldc_I4_2:
                case Code.Ldc_I4_3:
                case Code.Ldc_I4_4:
                case Code.Ldc_I4_5:
                case Code.Ldc_I4_6:
                case Code.Ldc_I4_7:
                case Code.Ldc_I4_8:
                case Code.Ldc_I4_S:
                case Code.Ldc_I4:
                    {
                        var v = c switch
                        {
                            Code.Ldc_I4_M1 => -1,
                            Code.Ldc_I4_0 => 0,
                            Code.Ldc_I4_1 => 1,
                            Code.Ldc_I4_2 => 2,
                            Code.Ldc_I4_3 => 3,
                            Code.Ldc_I4_4 => 4,
                            Code.Ldc_I4_5 => 5,
                            Code.Ldc_I4_6 => 6,
                            Code.Ldc_I4_7 => 7,
                            Code.Ldc_I4_8 => 8,
                            _ => (int)instr.Operand,
                        };
                        Stack.Add(new(v, StackValueType.Struct));
                        break;
                    }
                case Code.Ldc_I8:
                    {
                        Stack.Add(new((long)instr.Operand, StackValueType.Struct));
                        break;
                    }
                case Code.Ldc_R4:
                    {
                        Stack.Add(new((double)(float)instr.Operand, StackValueType.Struct));
                        break;
                    }
                case Code.Ldc_R8:
                    {
                        Stack.Add(new((double)instr.Operand, StackValueType.Struct));
                        break;
                    }
                case Code.Dup:
                    {
                        Stack.Add(Stack[^1].CloneIf(this));
                        break;
                    }
                case Code.Pop:
                    {
                        Pop();
                        break;
                    }
                case Code.Jmp:
                    {
                        throw new NotImplementedException();
                    }
                case Code.Call:
                case Code.Callvirt:
                case Code.Newobj:
                    {
                        var f = (TransformedExecutable)instr.Operand;
                        var argc = f.rawSig.ParameterCount;
                        var argv = CollectionsMarshal.AsSpan(Stack);
                        var r = f.Call(argv[^argc..], this);
                        for (int i = 0; i < argc; i++)
                        {
                            Pop();
                        }
                        if (f.rawSig.ReturnType != typeof(void) || c is Code.Newobj)
                        {
                            Stack.Add(r);
                        }
                        break;
                    }
                case Code.Calli:
                    {
                        var f = (TransformedTypedFunctionPointer)instr.Operand;
                        var argc = f.raw.ParameterCount;
                        var argv = CollectionsMarshal.AsSpan(Stack);
                        var r = f.Call(argv[^argc..], this);
                        for (int i = 0; i < argc; i++)
                        {
                            Pop();
                        }
                        if (f.raw.ReturnType != typeof(void))
                        {
                            Stack.Add(r);
                        }

                        break;
                    }
                case Code.Ret:
                    {
                        ProgramCounter = -1;
                        //todo
                        break;
                    }
                case Code.Br_S:
                case Code.Br:
                    {
                        ProgramCounter = (int)instr.Operand;
                        break;
                    }
                case Code.Brfalse_S:
                case Code.Brfalse:
                    {
                        if (!IsTrue(Pop()))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Brtrue_S:
                case Code.Brtrue:
                    {
                        if (IsTrue(Pop()))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Beq_S:
                case Code.Beq:
                    {
                        if (Compare2(false, Compared.Eq))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Bge_S:
                case Code.Bge:
                    {
                        if (Compare2(false, Compared.Eq | Compared.Gt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Bgt_S:
                case Code.Bgt:
                    {
                        if (Compare2(false, Compared.Gt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Ble_S:
                case Code.Ble:
                    {
                        if (Compare2(false, Compared.Eq | Compared.Lt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Blt_S:
                case Code.Blt:
                    {
                        if (Compare2(false, Compared.Lt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Bne_Un_S:
                case Code.Bne_Un:
                    {
                        if (Compare2(true, Compared.Gt | Compared.Lt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Bge_Un_S:
                case Code.Bge_Un:
                    {
                        if (Compare2(true, Compared.Eq | Compared.Gt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Bgt_Un_S:
                case Code.Bgt_Un:
                    {
                        if (Compare2(true, Compared.Gt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Ble_Un_S:
                case Code.Ble_Un:
                    {
                        if (Compare2(true, Compared.Eq | Compared.Lt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Blt_Un_S:
                case Code.Blt_Un:
                    {
                        if (Compare2(true, Compared.Lt))
                        {
                            goto case Code.Br;
                        }
                        break;
                    }
                case Code.Switch:
                    {
                        var v = Pop();
                        var i = v.TryReadAsInt64(false, false);
                        Assert(i is { }, "type mismatch");
                        var ix = i.Value;
                        var op = (int[])instr.Operand;
                        if (ix >= 0 && ix < op.Length && ix < Runner.instructions.Length)
                        {
                            ProgramCounter = op[(int)ix];
                        }
                        break;
                    }
                case Code.Ldind_I1:
                    {
                        Stack.Add(new((int)Pop().ReadAsRef<sbyte>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_U1:
                    {
                        Stack.Add(new((int)(uint)Pop().ReadAsRef<byte>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_I2:
                    {
                        Stack.Add(new((int)Pop().ReadAsRef<short>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_U2:
                    {
                        Stack.Add(new((int)(uint)Pop().ReadAsRef<ushort>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_I4:
                    {
                        Stack.Add(new(Pop().ReadAsRef<int>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_U4:
                    {
                        Stack.Add(new((int)Pop().ReadAsRef<uint>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_I8:
                    {
                        Stack.Add(new(Pop().ReadAsRef<long>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_I:
                    {
                        Stack.Add(new(Pop().ReadAsRef<nint>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_R4:
                    {
                        Stack.Add(new((double)Pop().ReadAsRef<float>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_R8:
                    {
                        Stack.Add(new(Pop().ReadAsRef<double>(), StackValueType.Struct));
                        break;
                    }
                case Code.Ldind_Ref:
                    {
                        var o = Pop().ReadAsRef<object>();
                        Stack.Add(new(o, StackValueType.None));
                        break;
                    }
                case Code.Stind_Ref:
                    {
                        var val = Pop();
                        var addr = Pop().TryReadAsInt64(false);
                        Assert(addr is { }, "type mismatch");
                        Assert(val.TryReadAsObject(out var o), "type mismatch");
                        Unsafe.AsRef<object?>((void*)(nint)addr) = o;
                        break;
                    }
                case Code.Stind_I1:
                    {
                        StIndCore<sbyte>();
                        break;
                    }
                case Code.Stind_I2:
                    {
                        StIndCore<short>();
                        break;
                    }
                case Code.Stind_I4:
                    {
                        StIndCore<int>();
                        break;
                    }
                case Code.Stind_I8:
                    {
                        StIndCore<long>();
                        break;
                    }
                case Code.Stind_R4:
                    {
                        StIndCore<float>();
                        break;
                    }
                case Code.Stind_R8:
                    {
                        StIndCore<double>();
                        break;
                    }
                case Code.Add:
                    {
                        NumericOp((a, b) => a + b, (a, b) => a + b, (a, b) => a + b, (ref a, b, _) =>
                        {
                            a += (nint)b;
                        });
                        break;
                    }
                case Code.Sub:
                    {
                        NumericOp((a, b) => a - b, (a, b) => a - b, (a, b) => a - b, (ref a, b, f) =>
                        {
                            Assert(!f, "type mismatch");
                            a -= (nint)b;
                        });
                        break;
                    }
                case Code.Mul:
                    {
                        NumericOp((a, b) => a * b, (a, b) => a * b, (a, b) => a * b,
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Div:
                    {
                        NumericOp((a, b) => a / b, (a, b) => a / b, (a, b) => a / b,
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Div_Un:
                    {
                        NumericOp((a, b) => (int)((uint)a / (uint)b),
                            (a, b) => (long)((ulong)a / (ulong)b),
                            (a, b) => AsserT<float>("type mismatch"),
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Rem:
                    {
                        NumericOp((a, b) => a % b, (a, b) => a % b, (a, b) => a % b,
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Rem_Un:
                    {
                        NumericOp((a, b) => (int)((uint)a % (uint)b),
                            (a, b) => (long)((ulong)a % (ulong)b),
                            (a, b) => AsserT<float>("type mismatch"),
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.And:
                    {
                        NumericOp((a, b) => a & b, (a, b) => a & b,
                            (a, b) => AsserT<float>("type mismatch"),
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Or:
                    {
                        NumericOp((a, b) => a | b, (a, b) => a | b,
                            (a, b) => AsserT<float>("type mismatch"),
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Xor:
                    {
                        NumericOp((a, b) => a ^ b, (a, b) => a ^ b,
                            (a, b) => AsserT<float>("type mismatch"),
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Shl:
                    {
                        NumericOp((a, b) => a << b, (a, b) => a << (int)b,
                            (a, b) => AsserT<float>("type mismatch"),
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Shr:
                    {
                        NumericOp((a, b) => a >> b, (a, b) => a >> (int)b,
                            (a, b) => AsserT<float>("type mismatch"),
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Shr_Un:
                    {
                        NumericOp((a, b) => (int)((uint)a >> b), (a, b) => (long)((ulong)a >> (int)b),
                            (a, b) => AsserT<float>("type mismatch"),
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Neg:
                    {
                        NumericNop(a => -a, a => -a, a => -a);
                        break;
                    }
                case Code.Not:
                    {
                        NumericNop(a => ~a, a => ~a, a => AsserT<float>("type mismatch"));
                        break;
                    }
                case Code.Conv_I1:
                    {
                        Conv(1, true);
                        break;
                    }
                case Code.Conv_I2:
                    {
                        Conv(2, true);
                        break;
                    }
                case Code.Conv_I4:
                    {
                        Conv(4, true);
                        break;
                    }
                case Code.Conv_I8:
                    {
                        Conv(8, true);
                        break;
                    }
                case Code.Conv_R4:
                    {
                        ConvF(4, true);
                        break;
                    }
                case Code.Conv_R8:
                    {
                        ConvF(8, true);
                        break;
                    }
                case Code.Conv_U4:
                    {
                        Conv(4, false);
                        break;
                    }
                case Code.Conv_U8:
                    {
                        Conv(8, false);
                        break;
                    }
                case Code.Conv_R_Un:
                    {
                        ConvF(8, false);
                        break;
                    }
                case Code.Cpobj:
                    {
                        // unsafe
                        var t = (Type)instr.Operand;
                        var size = Helpers.SizeOf(t);
                        var src = Pop().TryReadAsInt64(false);
                        var dest = Pop().TryReadAsInt64(false);
                        Assert(dest is { } && src is { }, "type mismatch");
                        Unsafe.CopyBlock((void*)(nint)dest.Value, (void*)(nint)src.Value, (uint)size);
                        break;
                    }
                case Code.Ldobj:
                    {
                        TypedLdobj((Type)instr.Operand);
                        break;
                    }
                case Code.Ldstr:
                    {
                        Stack.Add(new((string)instr.Operand, StackValueType.None));
                        break;
                    }
                case Code.Castclass:
                    {
                        var t = (Type)instr.Operand;
                        if (!IsInst(t, out _))
                        {
                            throw new InvalidCastException();
                        }
                        break;
                    }
                case Code.Isinst:
                    {
                        var t = (Type)instr.Operand;
                        if (!IsInst(t, out _))
                        {
                            Pop();
                            Stack.Add(new(null, StackValueType.None));
                        }
                        break;
                    }
                case Code.Unbox:
                    {
                        var t = (Type)instr.Operand;
                        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Nullable<>))
                        {
                            throw new InvalidOperationException("does not implemented in coreclr");
                        }
                        else
                        {
                            UnboxNN(t);
                        }
                        break;
                    }
                case Code.Throw:
                    {
                        throw (Exception)Pop().value!;
                    }
                case Code.Ldfld:
                    {
                        var f = (TransformedGetter)instr.Operand;
                        var r = f.Call(this, Stack[^1]);
                        Pop();
                        Stack.Add(r);
                        break;
                    }
                case Code.Ldflda:
                    {
                        var f = (TransformedRefer)instr.Operand;
                        var r = f.Call(this, Stack[^1]);
                        Pop();
                        Stack.Add(r);
                        break;
                    }
                case Code.Stfld:
                    {
                        var f = (TransformedSetter)instr.Operand;
                        var v = Pop();
                        var self = Pop();
                        f.Call(self, v);
                        break;
                    }
                case Code.Ldsfld:
                    {
                        var f = (TransformedGetter)instr.Operand;
                        var r = f.Call(this, default);
                        Stack.Add(r);
                        break;
                    }
                case Code.Ldsflda:
                    {
                        var f = (TransformedRefer)instr.Operand;
                        var r = f.Call(this, default);
                        Stack.Add(r);
                        break;
                    }
                case Code.Stsfld:
                    {
                        var f = (TransformedSetter)instr.Operand;
                        f.Call(default, Pop());
                        break;
                    }
                case Code.Stobj:
                    {
                        TypedStobj((Type)instr.Operand);
                        break;
                    }
                case Code.Conv_Ovf_I1_Un:
                    {
                        ConvO(1, false, true);
                        break;
                    }
                case Code.Conv_Ovf_I2_Un:
                    {
                        ConvO(2, false, true);
                        break;
                    }
                case Code.Conv_Ovf_I4_Un:
                    {
                        ConvO(4, false, true);
                        break;
                    }
                case Code.Conv_Ovf_I8_Un:
                    {
                        ConvO(8, false, true);
                        break;
                    }
                case Code.Conv_Ovf_U1_Un:
                    {
                        ConvO(1, false, false);
                        break;
                    }
                case Code.Conv_Ovf_U2_Un:
                    {
                        ConvO(2, false, false);
                        break;
                    }
                case Code.Conv_Ovf_U4_Un:
                    {
                        ConvO(4, false, false);
                        break;
                    }
                case Code.Conv_Ovf_U8_Un:
                    {
                        ConvO(8, false, false);
                        break;
                    }
                case Code.Conv_Ovf_I_Un:
                    {
                        ConvO(sizeof(nint), false, true);
                        break;
                    }
                case Code.Conv_Ovf_U_Un:
                    {
                        ConvO(sizeof(nint), false, false);
                        break;
                    }
                case Code.Box:
                    {
                        var t = (Type)instr.Operand;
                        if (!t.IsValueType)
                        {
                            goto case Code.Castclass;
                        }
                        var cur = Pop();
                        Assert(cur.type is StackValueType.Struct or StackValueType.Nullable, "type mismatch");
                        if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Nullable<>))
                        {
                            t = t.GetGenericArguments()[0];
                        }
                        cur.type = StackValueType.Struct;
                        if (cur.value is double d)
                        {
                            if (t == typeof(float))
                            {
                                cur.value = (float)d;
                            }
                        }
                        else if (cur.TryReadAsInt64(false) is { } x)
                        {
                            bool enu = false;
                            var o = t;
                            if (t.IsEnum)
                            {
                                t = t.GetEnumUnderlyingType();
                                enu = true;
                            }
                            object? re = cur.value;
                            if (t == typeof(bool))
                            {
                                re = x != 0;
                            }
                            else if (t == typeof(byte))
                            {
                                re = (byte)x;
                            }
                            else if (t == typeof(sbyte))
                            {
                                re = (sbyte)x;
                            }
                            else if (t == typeof(short))
                            {
                                re = (short)x;
                            }
                            else if (t == typeof(ushort))
                            {
                                re = (ushort)x;
                            }
                            else if (t == typeof(int))
                            {
                                re = (int)x;
                            }
                            else if (t == typeof(uint))
                            {
                                re = (uint)x;
                            }
                            else if (t == typeof(nuint))
                            {
                                re = (nuint)x;
                            }
                            else if (t == typeof(ulong))
                            {
                                re = (ulong)x;
                            }
                            else if (t == typeof(char))
                            {
                                re = (char)x;
                            }
                            else
                            {
                                var y = cur.TryReadAsInt64(true)!.Value;
                                if (t == typeof(nint))
                                {
                                    re = (nint)y;
                                }
                                else if (t == typeof(long))
                                {
                                    re = (long)y;
                                }
                            }
                            if (enu)
                            {
                                Assert(re is not null, "type mismatch");
                                t = o;
                                re = Enum.ToObject(o, re);
                            }
                            cur.value = re;
                        }
                        if (cur.value?.GetType() is not { } typ)
                        {
                            typ = cur.typeIf;
                        }
                        Assert(t == typ, "type mismatch");
                        Stack.Add(new(cur.value, StackValueType.None));
                        break;
                    }
                case Code.Newarr:
                    {
                        var f = Pop().TryReadAsInt64(true);
                        Assert(f is { } fx, "type mismatch");
                        Unsafe.SkipInit(out fx);
                        Stack.Add(new(Array.CreateInstance((Type)instr.Operand, (int)fx), StackValueType.None));
                        break;
                    }
                case Code.Ldlen:
                    {
                        var arr = GetArray();
                        Stack.Add(new((nint)arr.LongLength, StackValueType.Struct));
                        break;
                    }
                case Code.Ldelema:
                    {
                        Ldelema((Type)instr.Operand);
                        break;
                    }
                case Code.Ldelem_I1:
                    {
                        Ldelem(typeof(sbyte));
                        break;
                    }
                case Code.Ldelem_U1:
                    {
                        Ldelem(typeof(byte));
                        break;
                    }
                case Code.Ldelem_I2:
                    {
                        Ldelem(typeof(short));
                        break;
                    }
                case Code.Ldelem_U2:
                    {
                        Ldelem(typeof(ushort));
                        break;
                    }
                case Code.Ldelem_I4:
                    {
                        Ldelem(typeof(int));
                        break;
                    }
                case Code.Ldelem_U4:
                    {
                        Ldelem(typeof(uint));
                        break;
                    }
                case Code.Ldelem_I8:
                    {
                        Ldelem(typeof(long));
                        break;
                    }
                case Code.Ldelem_I:
                    {
                        Ldelem(typeof(nint));
                        break;
                    }
                case Code.Ldelem_R4:
                    {
                        Ldelem(typeof(float));
                        break;
                    }
                case Code.Ldelem_R8:
                    {
                        Ldelem(typeof(double));
                        break;
                    }
                case Code.Ldelem_Ref:
                    {
                        Ldelem(typeof(object));
                        break;
                    }
                case Code.Stelem_I:
                    {
                        Stelem(typeof(nint));
                        break;
                    }
                case Code.Stelem_I1:
                    {
                        Stelem(typeof(sbyte));
                        break;
                    }
                case Code.Stelem_I2:
                    {
                        Stelem(typeof(short));
                        break;
                    }
                case Code.Stelem_I4:
                    {
                        Stelem(typeof(int));
                        break;
                    }
                case Code.Stelem_I8:
                    {
                        Stelem(typeof(long));
                        break;
                    }
                case Code.Stelem_R4:
                    {
                        Stelem(typeof(float));
                        break;
                    }
                case Code.Stelem_R8:
                    {
                        Stelem(typeof(double));
                        break;
                    }
                case Code.Stelem_Ref:
                    {
                        Stelem(typeof(object));
                        break;
                    }
                case Code.Ldelem_Any:
                    {
                        Ldelem((Type)instr.Operand);
                        break;
                    }
                case Code.Stelem_Any:
                    {
                        Stelem((Type)instr.Operand);
                        break;
                    }
                case Code.Unbox_Any:
                    {
                        var t = (Type)instr.Operand;
                        Unbox(t);
                        break;
                    }
                case Code.Conv_Ovf_I1:
                    {
                        ConvO(1, true, true);
                        break;
                    }
                case Code.Conv_Ovf_U1:
                    {
                        ConvO(1, true, false);
                        break;
                    }
                case Code.Conv_Ovf_I2:
                    {
                        ConvO(2, true, true);
                        break;
                    }
                case Code.Conv_Ovf_U2:
                    {
                        ConvO(2, true, false);
                        break;
                    }
                case Code.Conv_Ovf_I4:
                    {
                        ConvO(4, true, true);
                        break;
                    }
                case Code.Conv_Ovf_U4:
                    {
                        ConvO(4, true, false);
                        break;
                    }
                case Code.Conv_Ovf_I8:
                    {
                        ConvO(8, true, true);
                        break;
                    }
                case Code.Conv_Ovf_U8:
                    {
                        ConvO(8, true, false);
                        break;
                    }
                case Code.Refanyval:
                    {
                        throw new NotImplementedException();
                    }
                case Code.Ckfinite:
                    {
                        var v = Stack[^1];
                        Assert(v.type is StackValueType.Struct && v.value is double vx, "type mismatch");
                        Unsafe.SkipInit(out vx);
                        if (double.IsNaN(vx) || double.IsInfinity(vx))
                        {
                            throw new ArithmeticException();
                        }
                        break;
                    }
                case Code.Mkrefany:
                    {
                        throw new NotImplementedException();
                    }
                case Code.Ldtoken:
                    {
                        Stack.Add(new(instr.Operand switch
                        {
                            MethodBase m => m.MethodHandle,
                            Type m => m.TypeHandle,
                            FieldInfo m => m.FieldHandle,
                            _ => AsserT<object>("bad instr"),
                        }, StackValueType.Struct));
                        break;
                    }
                case Code.Conv_U2:
                    {
                        Conv(2, false);
                        break;
                    }
                case Code.Conv_U1:
                    {
                        Conv(1, false);
                        break;
                    }
                case Code.Conv_I:
                    {
                        Conv(sizeof(nint), true);
                        break;
                    }
                case Code.Conv_Ovf_I:
                    {
                        ConvO(sizeof(nint), true, true);
                        break;
                    }
                case Code.Conv_Ovf_U:
                    {
                        ConvO(sizeof(nint), true, false);
                        break;
                    }
                case Code.Add_Ovf:
                    {
                        NumericOp((a, b) => checked(a + b),
                            (a, b) => checked(a + b),
                            (a, b) => a + b,
                            (ref a, b, f) =>
                        {
                            a = checked(a + (nint)b);
                        });
                        break;
                    }
                case Code.Add_Ovf_Un:
                    {
                        NumericOp(
                            (a, b) => (int)checked(unchecked((uint)a) + unchecked((uint)b)),
                            (a, b) => (long)checked(unchecked((ulong)a) + unchecked((ulong)b)),
                            (a, b) => a + b,
                            (ref a, b, f) =>
                        {
                            a = (nint)checked(unchecked((nuint)a) + unchecked((nuint)b));
                        });
                        break;
                    }
                case Code.Mul_Ovf:
                    {
                        NumericOp((a, b) => checked(a * b),
                            (a, b) => checked(a * b),
                            (a, b) => a * b,
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Mul_Ovf_Un:
                    {
                        NumericOp(
                            (a, b) => (int)checked(unchecked((uint)a) * unchecked((uint)b)),
                            (a, b) => (long)checked(unchecked((ulong)a) * unchecked((ulong)b)),
                            (a, b) => a * b,
                            (ref a, b, f) => Assert(false, "type mismatch"));
                        break;
                    }
                case Code.Sub_Ovf:
                    {
                        NumericOp((a, b) => checked(a - b),
                            (a, b) => checked(a - b),
                            (a, b) => a - b,
                            (ref a, b, f) =>
                        {
                            a = checked(a - (nint)b);
                        });
                        break;
                    }
                case Code.Sub_Ovf_Un:
                    {
                        NumericOp(
                            (a, b) => (int)checked(unchecked((uint)a) - unchecked((uint)b)),
                            (a, b) => (long)checked(unchecked((ulong)a) - unchecked((ulong)b)),
                            (a, b) => a - b,
                            (ref a, b, f) =>
                        {
                            a = (nint)checked(unchecked((nuint)a) - unchecked((nuint)b));
                        });
                        break;
                    }
                case Code.Endfinally:
                    {
                        var at = instr.exceptionState;
                        ref var ex = ref exBlocks[at];
                        //Assert(ex.type is ExceptionHandlerType.Finally or ExceptionHandlerType.Fault, "wrong Endfinally usage");
                        var re = ex.ExceptionUnwinding;
                        var pc = ex.PCUnwinding;
                        ex.Reset();
                        if (re is { } exr)
                        {
                            throw new GoodThrowNotException(re!, false);
                        }
                        else
                        {
                            var x = pc!.Value;
                            Leaving(x, ex.SearchNext);
                        }
                        break;
                    }
                case Code.Leave:
                case Code.Leave_S:
                    {
                        Leaving((int)instr.Operand, instr.exceptionState);
                        break;
                    }
                case Code.Stind_I:
                    {
                        StIndCore<nint>();
                        break;
                    }
                case Code.Conv_U:
                    {
                        Conv(sizeof(nint), false);
                        break;
                    }
                case Code.Arglist:
                    {
                        throw new NotImplementedException();
                    }
                case Code.Ceq:
                    {
                        Stack.Add(new(Compare2(false, Compared.Eq) ? 1 : 0, StackValueType.Struct));
                        break;
                    }
                case Code.Cgt:
                    {
                        Stack.Add(new(Compare2(false, Compared.Gt) ? 1 : 0, StackValueType.Struct));
                        break;
                    }
                case Code.Cgt_Un:
                    {
                        Stack.Add(new(Compare2(true, Compared.Gt) ? 1 : 0, StackValueType.Struct));
                        break;
                    }
                case Code.Clt:
                    {
                        Stack.Add(new(Compare2(false, Compared.Lt) ? 1 : 0, StackValueType.Struct));
                        break;
                    }
                case Code.Clt_Un:
                    {
                        Stack.Add(new(Compare2(true, Compared.Lt) ? 1 : 0, StackValueType.Struct));
                        break;
                    }
                case Code.Ldftn:
                    {
                        Stack.Add(new(((TransformedFunctionPointer)instr.Operand).Value, StackValueType.Struct));
                        break;
                    }
                case Code.Ldvirtftn:
                    {
                        var u = Pop();
                        Assert(u.TryReadAsObject(out var o), "type mismatch");
                        Stack.Add(new(((TransformedVirtualFunctionPointer)instr.Operand).Call(o), StackValueType.Struct));
                        break;
                    }
                case Code.Localloc:
                    {
                        Assert(Pop().TryReadAsInt64(false) is { } f, "");
                        Unsafe.SkipInit(out f);
                        nint value = Marshal.AllocHGlobal((int)f);
                        buffers.Add(value);
                        Stack.Add(new(value, StackValueType.Struct));
                        break;
                    }
                case Code.Endfilter:
                    {
                        var at = instr.exceptionState;
                        ref var ex = ref exBlocks[at];
                        //Assert(ex.type is ExceptionHandlerType.Filter, "wrong Endfilter usage");
                        var v = Pop();
                        var vi = v.TryReadAsInt64(false) ?? 0;
                        var vim = vi != 0;
                        if (vim)
                        {
                            Stack.Clear();
                            Stack.Add(new(ex.ExceptionUnwinding, StackValueType.None));
                            ProgramCounter = ex.CatchFrom;
                            ex.Filtering = false;
                        }
                        else
                        {
                            var re = ex.ExceptionUnwinding!;
                            ProgramCounter = ex.TryFrom + 1;
                            ex.Reset();
                            throw new FilterFailedException(re, at);
                        }
                        break;
                    }
                case Code.Unaligned:
                    {
                        break;
                    }
                case Code.Volatile:
                    {
                        break;
                    }
                case Code.Tail:
                    {
                        break;
                    }
                case Code.Initobj:
                    {
                        var addr = Pop();
                        if (addr.TryReadAsInt64(false) is { } addrs)
                        {
                            Unsafe.InitBlock((void*)addrs, 0, (uint)instr.extra);
                        }
                        else
                        {
                            Assert(false, "type mismatch");
                        }
                        break;
                    }
                case Code.Constrained:
                    {
                        break;
                    }
                case Code.Cpblk:
                    {
                        Assert(Pop().TryReadAsInt64(false) is { } sz, "");
                        Assert(Pop().TryReadAsInt64(false) is { } src, "");
                        Assert(Pop().TryReadAsInt64(false) is { } dst, "");
                        Unsafe.SkipInit(out sz);
                        Unsafe.SkipInit(out src);
                        Unsafe.SkipInit(out dst);
                        Unsafe.CopyBlock((void*)dst, (void*)src, (uint)sz);
                        break;
                    }
                case Code.Initblk:
                    {
                        Assert(Pop().TryReadAsInt64(false) is { } sz, "");
                        Assert(Pop().TryReadAsInt64(false) is { } v, "");
                        Assert(Pop().TryReadAsInt64(false) is { } addr, "");
                        Unsafe.SkipInit(out sz);
                        Unsafe.SkipInit(out v);
                        Unsafe.SkipInit(out addr);
                        Unsafe.InitBlock((void*)addr, (byte)v, (uint)sz);
                        break;
                    }
                case Code.No:
                    {
                        break;
                    }
                case Code.Rethrow:
                    {
                        var at = instr.exceptionState;
                        ref var ex = ref exBlocks[at];
                        var ee = ex.ExceptionUnwinding;
                        ex.Reset();
                        throw new GoodThrowNotException(ee!, true);
                    }
                case Code.Sizeof:
                    {
                        Stack.Add(new((int)instr.extra, StackValueType.Struct));
                        break;
                    }
                case Code.Refanytype:
                    {
                        throw new NotImplementedException();
                    }
                case Code.Readonly:
                    {
                        break;
                    }
            }

        }
    }

}
