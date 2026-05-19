using MonoMod.Utils;
using System.Runtime.CompilerServices;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class ConversionTests
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(ConversionTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        [Fact]
        public void CheckedArithmeticTest()
        {
            TestHelper(nameof(CheckedArithmetic));
        }
        [Fact]
        public void CheckedArithmetic()
        {
            int i100 = 100; int i200 = 200;
            Assert.Equal(300, checked(i100 + i200));
            int i30 = 30; int i80 = 80;
            Assert.Equal(-50, checked(i30 - i80));
            int i40 = 40; int i3 = 3;
            Assert.Equal(120, checked(i40 * i3));

            long l100 = 100L; long l200 = 200L;
            Assert.Equal(300L, checked(l100 + l200));
            long l30 = 30L; long l80 = 80L;
            Assert.Equal(-50L, checked(l30 - l80));
            long l40 = 40L; long l3 = 3L;
            Assert.Equal(120L, checked(l40 * l3));
        }

        [Fact]
        public void CheckedArithmeticUnsignedTest()
        {
            TestHelper(nameof(CheckedArithmeticUnsigned));
        }
        [Fact]
        public void CheckedArithmeticUnsigned()
        {
            uint u100 = 100u; uint u200 = 200u;
            Assert.Equal(300u, checked(u100 + u200));
            uint u200b = 200u; uint u150 = 150u;
            Assert.Equal(50u, checked(u200b - u150));
            uint u25 = 25u; uint u4 = 4u;
            Assert.Equal(100u, checked(u25 * u4));

            ulong ul100 = 100UL; ulong ul200 = 200UL;
            Assert.Equal(300UL, checked(ul100 + ul200));
            ulong ul200b = 200UL; ulong ul150 = 150UL;
            Assert.Equal(50UL, checked(ul200b - ul150));
            ulong ul25 = 25UL; ulong ul4 = 4UL;
            Assert.Equal(100UL, checked(ul25 * ul4));
        }

        [Fact]
        public void CheckedArithmeticOverflowTest()
        {
            TestHelper(nameof(CheckedArithmeticOverflow));
        }
        [Fact]
        public void CheckedArithmeticOverflow()
        {
            int imax = int.MaxValue;
            try { int x = checked(imax + 1); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            int imin = int.MinValue;
            try { int x = checked(imin - 1); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            try { int x = checked(imax * 2); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            long big = 10000000L;
            try { long x = checked(big * big * big); Assert.Fail("should have thrown"); } catch (OverflowException) { }
        }

        [Fact]
        public void UnsignedDivRemTest()
        {
            TestHelper(nameof(UnsignedDivRem));
        }
        [Fact]
        public void UnsignedDivRem()
        {
            uint d10 = 10u; uint d4 = 4u;
            Assert.Equal(2u, d10 / d4);
            Assert.Equal(2u, d10 % d4);

            ulong dl25 = 25UL; ulong dl5 = 5UL;
            Assert.Equal(5UL, dl25 / dl5);
            ulong dl28 = 28UL; ulong dl5b = 5UL;
            Assert.Equal(3UL, dl28 % dl5b);
        }

        [Fact]
        public void UnsignedShiftTest()
        {
            TestHelper(nameof(UnsignedShift));
        }
        [Fact]
        public void UnsignedShift()
        {
            uint s0 = 0xFFFFFFFFu; int s2 = 2;
            Assert.Equal(0x3FFFFFFFu, s0 >> s2);
            uint s1 = 0xFFFFFFFFu; int s8 = 8;
            Assert.Equal(0x00FFFFFFu, s1 >> s8);

            ulong sl0 = unchecked((ulong)(-1L)); int sl60 = 60;
            Assert.Equal(15UL, sl0 >> sl60);
            ulong sl1 = 0xFFFFFFFFUL; int sl4 = 4;
            Assert.Equal(0x0FFFFFFFUL, sl1 >> sl4);
        }

        [Fact]
        public void CheckedConversionTest()
        {
            TestHelper(nameof(CheckedConversion));
        }
        [Fact]
        public void CheckedConversion()
        {
            int v50 = 50;
            Assert.Equal((sbyte)50, checked((sbyte)v50));
            int v300 = 300;
            Assert.Equal((short)300, checked((short)v300));
            long v1000 = 1000;
            Assert.Equal(1000, checked((int)v1000));
            int v255 = 255;
            Assert.Equal(255, checked((byte)v255));
            int v60000 = 60000;
            Assert.Equal(60000, checked((ushort)v60000));

            int v200 = 200;
            try { sbyte x = checked((sbyte)v200); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            int v500 = 500;
            try { byte x = checked((byte)v500); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            int v40000 = 40000;
            try { short x = checked((short)v40000); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            int vneg1 = -1;
            try { ushort x = checked((ushort)vneg1); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            long v3b = 3000000000L;
            try { int x = checked((int)v3b); Assert.Fail("should have thrown"); } catch (OverflowException) { }
        }

        [Fact]
        public void CheckedUnsignedConversionTest()
        {
            TestHelper(nameof(CheckedUnsignedConversion));
        }
        [Fact]
        public void CheckedUnsignedConversion()
        {
            uint vu100 = 100u;
            Assert.Equal((byte)100, checked((byte)vu100));
            uint vu50000 = 50000u;
            Assert.Equal((ushort)50000, checked((ushort)vu50000));
            ulong vul200 = 200UL;
            Assert.Equal(200u, checked((uint)vul200));
            ulong vul255 = 255UL;
            Assert.Equal((byte)255, checked((byte)vul255));
            ulong vul65535 = 65535UL;
            Assert.Equal((ushort)65535, checked((ushort)vul65535));

            uint vu300 = 300u;
            try { byte x = checked((byte)vu300); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            uint vu70000 = 70000u;
            try { ushort x = checked((ushort)vu70000); Assert.Fail("should have thrown"); } catch (OverflowException) { }
            ulong vul5b = 5000000000UL;
            try { uint x = checked((uint)vul5b); Assert.Fail("should have thrown"); } catch (OverflowException) { }
        }

        [Fact]
        public void NativeIntConversionTest()
        {
            TestHelper(nameof(NativeIntConversion));
        }
        [Fact]
        public void NativeIntConversion()
        {
            Assert.Equal((nint)42, (nint)42);
            Assert.Equal((nuint)99, (nuint)99u);
            int x = 123;
            Assert.Equal((nint)123, (nint)x);
            long l = 456;
            Assert.Equal((long)(nint)456L, (long)(nint)l);
        }

        [Fact]
        public void FloatToIntegerConversionTest()
        {
            TestHelper(nameof(FloatToIntegerConversion));
        }
        [Fact]
        public void FloatToIntegerConversion()
        {
            double f3_14 = 3.14;
            Assert.Equal(3, (int)f3_14);
            float ff3_14 = 3.14f;
            Assert.Equal(3, (int)ff3_14);
            double f3_99 = 3.99;
            Assert.Equal(3L, (long)f3_99);
            float ff3_14b = 3.14f;
            Assert.Equal(3u, (uint)ff3_14b);
        }

        [Fact]
        public void IntegerToFloatConversionTest()
        {
            TestHelper(nameof(IntegerToFloatConversion));
        }
        [Fact]
        public void IntegerToFloatConversion()
        {
            int if42a = 42;
            Assert.Equal(42f, (float)if42a);
            int if42b = 42;
            Assert.Equal(42.0, (double)if42b);
            uint if100u_a = 100u;
            Assert.Equal(100f, (float)if100u_a);
            uint if100u_b = 100u;
            Assert.Equal(100.0, (double)if100u_b);
            double if3_14 = 3.14;
            Assert.Equal(3.14f, (float)if3_14);
            float if3_14f = 3.14f;
            Assert.Equal(3.1400001049041748, (double)if3_14f);
        }

        [Fact]
        public void SmallIntegerConversionTest()
        {
            TestHelper(nameof(SmallIntegerConversion));
        }
        [Fact]
        public void SmallIntegerConversion()
        {
            int sc100 = 100;
            Assert.Equal((byte)100, (byte)sc100);
            int scNeg50 = -50;
            Assert.Equal((sbyte)(-50), (sbyte)scNeg50);
            int sc30000 = 30000;
            Assert.Equal((ushort)30000, (ushort)sc30000);
            int scNeg20000 = -20000;
            Assert.Equal((short)(-20000), (short)scNeg20000);
        }

        [Fact]
        public void FiniteCheckTest()
        {
            TestHelper(nameof(FiniteCheck));
        }
        [Fact]
        public void FiniteCheck()
        {
            float f1 = (float)3.14;
            Assert.True(!float.IsNaN(f1) && !float.IsInfinity(f1));
            float f2 = (float)(-42.0);
            Assert.True(!float.IsNaN(f2) && !float.IsInfinity(f2));

            float maxF = (float)3.402823E+38;
            Assert.True(!float.IsNaN(maxF) && !float.IsInfinity(maxF));
            Assert.True(maxF > 1E+38f);
        }

        [Fact]
        public void AllComparisonTest()
        {
            TestHelper(nameof(AllComparison));
        }
        [Fact]
        public void AllComparison()
        {
            Assert.Equal(1, 5 == 5 ? 1 : 0);
            Assert.Equal(1, 5 > 3 ? 1 : 0);
            Assert.Equal(1, 3 < 5 ? 1 : 0);
            Assert.Equal(0, 5 > 5 ? 1 : 0);
            Assert.Equal(0, 5 < 5 ? 1 : 0);

            long la = 100; long lb = 200;
            Assert.Equal(1, la < lb ? 1 : 0);
            Assert.Equal(1, lb > la ? 1 : 0);
            Assert.Equal(0, la > lb ? 1 : 0);

            float fa = 1.5f; float fb = 2.5f;
            Assert.Equal(1, fa < fb ? 1 : 0);
            Assert.Equal(0, fa > fb ? 1 : 0);
        }

        [Fact]
        public void UnsignedComparisonTest()
        {
            TestHelper(nameof(UnsignedComparison));
        }
        [Fact]
        public void UnsignedComparison()
        {
            uint ua = 100u; uint ub = 200u;
            Assert.Equal(1, ua < ub ? 1 : 0);
            Assert.Equal(1, ub > ua ? 1 : 0);

            ulong ula = 1000UL; ulong ulb = 2000UL;
            Assert.Equal(1, ula < ulb ? 1 : 0);
            Assert.Equal(1, ulb > ula ? 1 : 0);

            Assert.Equal(1, ua != ub ? 1 : 0);
            Assert.Equal(0, ua == ub ? 1 : 0);
        }

        [Fact]
        public unsafe void LocallocTest()
        {
            TestHelper(nameof(Localloc));
        }
        [Fact]
        public unsafe void Localloc()
        {
            byte* buf = stackalloc byte[32];
            buf[0] = 1;
            buf[31] = 99;
            Assert.Equal(1, buf[0]);
            Assert.Equal(99, buf[31]);
        }

        [Fact]
        public unsafe void LocallocLargeTest()
        {
            TestHelper(nameof(LocallocLarge));
        }
        [Fact]
        public unsafe void LocallocLarge()
        {
            int* buf = stackalloc int[16];
            for (int i = 0; i < 16; i++) buf[i] = i * i;
            Assert.Equal(0, buf[0]);
            Assert.Equal(225, buf[15]);
            Assert.Equal(49, buf[7]);
        }
    }
}
