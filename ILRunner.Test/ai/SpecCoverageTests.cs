using MonoMod.Utils;
using System.Runtime.CompilerServices;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    /// <summary>
    /// ECMA-335 spec coverage: type combinations not covered by other test files.
    /// Focus: native int, F direct arithmetic, &amp; pointer, O reference, missing single-instruction gaps.
    /// </summary>
    public class SpecCoverageTests
    {
        static int StaticFieldForLdsflda = 42;

        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(SpecCoverageTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        // ============ native int arithmetic ============

        [Fact] public void NativeIntAddTest() { TestHelper(nameof(NativeIntAdd)); }
        [Fact]
        public void NativeIntAdd()
        {
            nint a = 10; nint b = 20;
            nint c = a + b;
            Assert.Equal((nint)30, c);
        }

        [Fact] public void NativeIntSubTest() { TestHelper(nameof(NativeIntSub)); }
        [Fact]
        public void NativeIntSub()
        {
            nint a = 50; nint b = 17;
            nint c = a - b;
            Assert.Equal((nint)33, c);
        }

        [Fact] public void NativeIntMulTest() { TestHelper(nameof(NativeIntMul)); }
        [Fact]
        public void NativeIntMul()
        {
            nint a = 6; nint b = 7;
            nint c = a * b;
            Assert.Equal((nint)42, c);
        }

        [Fact] public void NativeIntDivTest() { TestHelper(nameof(NativeIntDiv)); }
        [Fact]
        public void NativeIntDiv()
        {
            nint a = 100; nint b = 3;
            nint c = a / b;
            Assert.Equal((nint)33, c);
        }

        [Fact] public void NativeIntRemTest() { TestHelper(nameof(NativeIntRem)); }
        [Fact]
        public void NativeIntRem()
        {
            nint a = 100; nint b = 3;
            nint c = a % b;
            Assert.Equal((nint)1, c);
        }

        [Fact] public void NativeIntNegTest() { TestHelper(nameof(NativeIntNeg)); }
        [Fact]
        public void NativeIntNeg()
        {
            nint a = 42;
            nint b = -a;
            Assert.Equal((nint)(-42), b);
        }

        [Fact] public void NativeIntNotTest() { TestHelper(nameof(NativeIntNot)); }
        [Fact]
        public void NativeIntNot()
        {
            nint a = unchecked((nint)0x5555555555555555);
            nint b = ~a;
            Assert.Equal(unchecked((nint)0xAAAAAAAAAAAAAAAA), b);
        }

        [Fact] public void NativeIntAndTest() { TestHelper(nameof(NativeIntAnd)); }
        [Fact]
        public void NativeIntAnd()
        {
            nint a = (nint)0b1100; nint b = (nint)0b1010;
            nint c = a & b;
            Assert.Equal((nint)0b1000, c);
        }

        [Fact] public void NativeIntOrTest() { TestHelper(nameof(NativeIntOr)); }
        [Fact]
        public void NativeIntOr()
        {
            nint a = (nint)0b1100; nint b = (nint)0b1010;
            nint c = a | b;
            Assert.Equal((nint)0b1110, c);
        }

        [Fact] public void NativeIntXorTest() { TestHelper(nameof(NativeIntXor)); }
        [Fact]
        public void NativeIntXor()
        {
            nint a = (nint)0b1100; nint b = (nint)0b1010;
            nint c = a ^ b;
            Assert.Equal((nint)0b0110, c);
        }

        // ============ native int shift ============

        [Fact] public void NativeIntShlTest() { TestHelper(nameof(NativeIntShl)); }
        [Fact]
        public void NativeIntShl()
        {
            nint a = 1; int b = 3;
            nint c = a << b;
            Assert.Equal((nint)8, c);
        }

        [Fact] public void NativeIntShrTest() { TestHelper(nameof(NativeIntShr)); }
        [Fact]
        public void NativeIntShr()
        {
            nint a = 16; int b = 2;
            nint c = a >> b;
            Assert.Equal((nint)4, c);
        }

        [Fact] public void NativeIntShrUnTest() { TestHelper(nameof(NativeIntShrUn)); }
        [Fact]
        public void NativeIntShrUn()
        {
            nuint a = unchecked((nuint)(-1)); int b = Unsafe.SizeOf<nuint>() * 8 - 4;
            nuint c = a >> b;
            Assert.Equal((nuint)15, c);
        }

        // ============ native int comparison (signed) ============

        [Fact] public void NativeIntCeqTest() { TestHelper(nameof(NativeIntCeq)); }
        [Fact]
        public void NativeIntCeq()
        {
            nint a = 42; nint b = 42; nint d = 99;
            Assert.Equal(1, a == b ? 1 : 0);
            Assert.Equal(0, a == d ? 1 : 0);
        }

        [Fact] public void NativeIntCgtTest() { TestHelper(nameof(NativeIntCgt)); }
        [Fact]
        public void NativeIntCgt()
        {
            nint a = 100; nint b = 50;
            Assert.Equal(1, a > b ? 1 : 0);
            Assert.Equal(0, b > a ? 1 : 0);
        }

        [Fact] public void NativeIntCltTest() { TestHelper(nameof(NativeIntClt)); }
        [Fact]
        public void NativeIntClt()
        {
            nint a = 10; nint b = 20;
            Assert.Equal(1, a < b ? 1 : 0);
            Assert.Equal(0, b < a ? 1 : 0);
        }

        // ============ native int comparison (unsigned) ============

        [Fact] public void NativeIntCgtUnTest() { TestHelper(nameof(NativeIntCgtUn)); }
        [Fact]
        public void NativeIntCgtUn()
        {
            nuint a = 200; nuint b = 100;
            Assert.Equal(1, a > b ? 1 : 0);
        }

        [Fact] public void NativeIntCltUnTest() { TestHelper(nameof(NativeIntCltUn)); }
        [Fact]
        public void NativeIntCltUn()
        {
            nuint a = 50; nuint b = 150;
            Assert.Equal(1, a < b ? 1 : 0);
        }

        // ============ native int conversion ============

        [Fact] public void NativeIntConvI4Test() { TestHelper(nameof(NativeIntConvI4)); }
        [Fact]
        public void NativeIntConvI4()
        {
            nint a = 123;
            int b = (int)a;
            Assert.Equal(123, b);
        }

        [Fact] public void NativeIntConvI8Test() { TestHelper(nameof(NativeIntConvI8)); }
        [Fact]
        public void NativeIntConvI8()
        {
            nint a = 456;
            long b = (long)a;
            Assert.Equal(456L, b);
        }

        [Fact] public void NativeIntConvI1Test() { TestHelper(nameof(NativeIntConvI1)); }
        [Fact]
        public void NativeIntConvI1()
        {
            nint a = unchecked((nint)(sbyte)(-50));
            sbyte b = (sbyte)a;
            Assert.Equal((sbyte)(-50), b);
        }

        [Fact] public void NativeIntConvI2Test() { TestHelper(nameof(NativeIntConvI2)); }
        [Fact]
        public void NativeIntConvI2()
        {
            nint a = -20000;
            short b = (short)a;
            Assert.Equal((short)(-20000), b);
        }

        [Fact] public void NativeIntConvU1Test() { TestHelper(nameof(NativeIntConvU1)); }
        [Fact]
        public void NativeIntConvU1()
        {
            nint a = 200;
            byte b = (byte)a;
            Assert.Equal((byte)200, b);
        }

        [Fact] public void NativeIntConvU2Test() { TestHelper(nameof(NativeIntConvU2)); }
        [Fact]
        public void NativeIntConvU2()
        {
            nint a = 60000;
            ushort b = (ushort)a;
            Assert.Equal((ushort)60000, b);
        }

        [Fact] public void NativeIntConvU4Test() { TestHelper(nameof(NativeIntConvU4)); }
        [Fact]
        public void NativeIntConvU4()
        {
            nint a = 42;
            uint b = (uint)a;
            Assert.Equal(42u, b);
        }

        [Fact] public void NativeIntConvU8Test() { TestHelper(nameof(NativeIntConvU8)); }
        [Fact]
        public void NativeIntConvU8()
        {
            nint a = 99;
            ulong b = (ulong)a;
            Assert.Equal(99UL, b);
        }

        [Fact] public void NativeIntConvITest() { TestHelper(nameof(NativeIntConvI)); }
        [Fact]
        public void NativeIntConvI()
        {
            int a = 42;
            nint b = (nint)a;
            Assert.Equal((nint)42, b);

            long c = 123L;
            nint d = (nint)c;
            Assert.Equal((nint)123, d);
        }

        [Fact] public void NativeIntConvUTest() { TestHelper(nameof(NativeIntConvU)); }
        [Fact]
        public void NativeIntConvU()
        {
            uint a = 100u;
            nuint b = (nuint)a;
            Assert.Equal((nuint)100, b);
        }

        // ============ F direct arithmetic (ldc.r4 / ldc.r8 on stack) ============

        [Fact] public void FloatAddTest() { TestHelper(nameof(FloatAdd)); }
        [Fact]
        public void FloatAdd()
        {
            float a = 1.5f; float b = 2.5f;
            float c = a + b;
            Assert.Equal(4.0f, c, 4);
        }

        [Fact] public void FloatSubTest() { TestHelper(nameof(FloatSub)); }
        [Fact]
        public void FloatSub()
        {
            float a = 10.0f; float b = 3.5f;
            float c = a - b;
            Assert.Equal(6.5f, c, 4);
        }

        [Fact] public void FloatMulTest() { TestHelper(nameof(FloatMul)); }
        [Fact]
        public void FloatMul()
        {
            float a = 3.0f; float b = 2.5f;
            float c = a * b;
            Assert.Equal(7.5f, c, 4);
        }

        [Fact] public void FloatDivTest() { TestHelper(nameof(FloatDiv)); }
        [Fact]
        public void FloatDiv()
        {
            float a = 7.0f; float b = 2.0f;
            float c = a / b;
            Assert.Equal(3.5f, c, 4);
        }

        [Fact] public void FloatRemTest() { TestHelper(nameof(FloatRem)); }
        [Fact]
        public void FloatRem()
        {
            float a = 7.5f; float b = 2.0f;
            float c = a % b;
            Assert.Equal(1.5f, c, 4);
        }

        [Fact] public void FloatNegTest() { TestHelper(nameof(FloatNeg)); }
        [Fact]
        public void FloatNeg()
        {
            float a = 3.14f;
            float b = -a;
            Assert.Equal(-3.14f, b, 4);
        }

        [Fact] public void DoubleAddTest() { TestHelper(nameof(DoubleAdd)); }
        [Fact]
        public void DoubleAdd()
        {
            double a = 1.5; double b = 2.5;
            double c = a + b;
            Assert.Equal(4.0, c, 10);
        }

        [Fact] public void DoubleSubTest() { TestHelper(nameof(DoubleSub)); }
        [Fact]
        public void DoubleSub()
        {
            double a = 10.0; double b = 3.5;
            double c = a - b;
            Assert.Equal(6.5, c, 10);
        }

        [Fact] public void DoubleMulTest() { TestHelper(nameof(DoubleMul)); }
        [Fact]
        public void DoubleMul()
        {
            double a = 3.0; double b = 2.5;
            double c = a * b;
            Assert.Equal(7.5, c, 10);
        }

        [Fact] public void DoubleDivTest() { TestHelper(nameof(DoubleDiv)); }
        [Fact]
        public void DoubleDiv()
        {
            double a = 10.0; double b = 3.0;
            double c = a / b;
            Assert.Equal(3.3333333333333335, c, 10);
        }

        [Fact] public void DoubleRemTest() { TestHelper(nameof(DoubleRem)); }
        [Fact]
        public void DoubleRem()
        {
            double a = 10.0; double b = 3.0;
            double c = a % b;
            Assert.Equal(1.0, c, 10);
        }

        [Fact] public void DoubleNegTest() { TestHelper(nameof(DoubleNeg)); }
        [Fact]
        public void DoubleNeg()
        {
            double a = 2.718;
            double b = -a;
            Assert.Equal(-2.718, b, 10);
        }

        // ============ managed pointer (&) arithmetic ============

        [Fact]
        public unsafe void ManagedPointerAddTest()
        {
            TestHelper(nameof(ManagedPointerAdd));
        }
        [Fact]
        public unsafe void ManagedPointerAdd()
        {
            int[] arr = [10, 20, 30, 40];
            ref int r = ref arr[0];
            ref int r2 = ref Unsafe.Add(ref r, 2);
            int val = r2;
            Assert.Equal(30, val);
        }

        [Fact]
        public unsafe void ManagedPointerSubTest()
        {
            TestHelper(nameof(ManagedPointerSub));
        }
        [Fact]
        public unsafe void ManagedPointerSub()
        {
            int[] arr = [10, 20, 30, 40];
            ref int r = ref arr[3];
            ref int r2 = ref Unsafe.Subtract(ref r, 2);
            int val = r2;
            Assert.Equal(20, val);
        }

        // ============ object reference comparison ============

        [Fact] public void ObjectRefCeqTest() { TestHelper(nameof(ObjectRefCeq)); }
        [Fact]
        public void ObjectRefCeq()
        {
            object a = new object();
            object b = a;
            object c = new object();
            Assert.Equal(1, a == b ? 1 : 0);
            Assert.Equal(0, a == c ? 1 : 0);
        }

        [Fact] public void ObjectRefCeqNullTest() { TestHelper(nameof(ObjectRefCeqNull)); }
        [Fact]
        public void ObjectRefCeqNull()
        {
            object? a = new object();
            object? b = null;
            Assert.Equal(0, a == b ? 1 : 0);
            Assert.Equal(1, b == null ? 1 : 0);
        }

        // ============ ldsflda ============

        [Fact]
        public unsafe void LdsfldaTest()
        {
            TestHelper(nameof(Ldsflda));
        }
        [Fact]
        public unsafe void Ldsflda()
        {
            ref int r = ref StaticFieldForLdsflda;
            int v = r;
            Assert.Equal(42, v);
            r = 99;
            Assert.Equal(99, StaticFieldForLdsflda);
            StaticFieldForLdsflda = 42; // restore
        }

        // ============ conv.r.un ============

        [Fact] public void ConvRUnTest() { TestHelper(nameof(ConvRUn)); }
        [Fact]
        public void ConvRUn()
        {
            uint a = 100u;
            double d = (double)a;
            Assert.Equal(100.0, d, 10);

            ulong b = 200UL;
            float f = (float)b;
            Assert.Equal(200.0f, f, 4);
        }

        // ============ mul.ovf.un ============

        [Fact] public void MulOvfUnTest() { TestHelper(nameof(MulOvfUn)); }
        [Fact]
        public void MulOvfUn()
        {
            uint a = 1000u; uint b = 1000u;
            uint c = checked(a * b);
            Assert.Equal(1000000u, c);
        }

        [Fact] public void MulOvfUnOverflowTest() { TestHelper(nameof(MulOvfUnOverflow)); }
        [Fact]
        public void MulOvfUnOverflow()
        {
            uint a = uint.MaxValue; uint b = 2u;
            try { uint c = checked(a * b); Assert.Fail("should have thrown"); }
            catch (OverflowException) { }
        }

        // ============ dup ============

        [Fact] public void DupStructFieldCompoundAssignTest() { TestHelper(nameof(DupStructFieldCompoundAssign)); }
        [Fact]
        public void DupStructFieldCompoundAssign()
        {
            DupStruct s = new DupStruct { X = 5 };
            s.X += 3;
            Assert.Equal(8, s.X);
        }

        public struct DupStruct { public int X; }

        // ============ unbox.any (enum / struct) ============

        public enum SpecEnum { A, B, C }

        [Fact] public void UnboxAnyEnumTest() { TestHelper(nameof(UnboxAnyEnum)); }
        [Fact]
        public void UnboxAnyEnum()
        {
            object boxed = SpecEnum.B;
            SpecEnum e = (SpecEnum)boxed;
            Assert.Equal(SpecEnum.B, e);
        }

        public struct SpecStruct { public int X; public int Y; }

        [Fact] public void UnboxAnyStructTest() { TestHelper(nameof(UnboxAnyStruct)); }
        [Fact]
        public void UnboxAnyStruct()
        {
            var original = new SpecStruct { X = 42, Y = 99 };
            object boxed = original;
            SpecStruct s = (SpecStruct)boxed;
            Assert.Equal(42, s.X);
            Assert.Equal(99, s.Y);
        }

        // ============ native int branch ============

        [Fact] public void NativeIntBeqTest() { TestHelper(nameof(NativeIntBeq)); }
        [Fact]
        public void NativeIntBeq()
        {
            nint a = 10; nint b = 10;
            if (a == b) { } else { Assert.Fail("should be eq"); }
            Assert.True(true);
        }

        [Fact] public void NativeIntBgeTest() { TestHelper(nameof(NativeIntBge)); }
        [Fact]
        public void NativeIntBge()
        {
            nint a = 20; nint b = 10;
            if (a >= b) { } else { Assert.Fail("should be ge"); }
            Assert.True(true);
        }

        [Fact] public void NativeIntBgtTest() { TestHelper(nameof(NativeIntBgt)); }
        [Fact]
        public void NativeIntBgt()
        {
            nint a = 30; nint b = 10;
            if (a > b) { } else { Assert.Fail("should be gt"); }
            Assert.True(true);
        }

        [Fact] public void NativeIntBleTest() { TestHelper(nameof(NativeIntBle)); }
        [Fact]
        public void NativeIntBle()
        {
            nint a = 5; nint b = 10;
            if (a <= b) { } else { Assert.Fail("should be le"); }
            Assert.True(true);
        }

        [Fact] public void NativeIntBltTest() { TestHelper(nameof(NativeIntBlt)); }
        [Fact]
        public void NativeIntBlt()
        {
            nint a = 5; nint b = 10;
            if (a < b) { } else { Assert.Fail("should be lt"); }
            Assert.True(true);
        }

        [Fact] public void NativeIntBneUnTest() { TestHelper(nameof(NativeIntBneUn)); }
        [Fact]
        public void NativeIntBneUn()
        {
            nuint a = 50; nuint b = 100;
            if (a != b) { } else { Assert.Fail("should be ne"); }
            Assert.True(true);
        }

        [Fact] public void NativeIntBgeUnTest() { TestHelper(nameof(NativeIntBgeUn)); }
        [Fact]
        public void NativeIntBgeUn()
        {
            nuint a = 200; nuint b = 100;
            if (a >= b) { } else { Assert.Fail("should be ge.un"); }
            Assert.True(true);
        }

        [Fact] public void NativeIntBleUnTest() { TestHelper(nameof(NativeIntBleUn)); }
        [Fact]
        public void NativeIntBleUn()
        {
            nuint a = 50; nuint b = 100;
            if (a <= b) { } else { Assert.Fail("should be le.un"); }
            Assert.True(true);
        }

        // ============ switch on native int ============

        [Fact] public void NativeIntSwitchTest() { TestHelper(nameof(NativeIntSwitch)); }
        [Fact]
        public void NativeIntSwitch()
        {
            nint v = 2;
            int result = (int)v switch
            {
                0 => 10,
                1 => 20,
                2 => 30,
                _ => 99,
            };
            Assert.Equal(30, result);
        }

        // ============ brfalse / brtrue on native int ============

        [Fact] public void NativeIntBrfalseTest() { TestHelper(nameof(NativeIntBrfalse)); }
        [Fact]
        public void NativeIntBrfalse()
        {
            nint zero = 0;
            if (zero == 0) { } else { Assert.Fail("should be zero"); }
            Assert.Equal((nint)0, zero);
        }

        [Fact] public void NativeIntBrtrueTest() { TestHelper(nameof(NativeIntBrtrue)); }
        [Fact]
        public void NativeIntBrtrue()
        {
            nint nonZero = 42;
            if (nonZero != 0) { } else { Assert.Fail("should be non-zero"); }
            Assert.Equal((nint)42, nonZero);
        }
    }
}
