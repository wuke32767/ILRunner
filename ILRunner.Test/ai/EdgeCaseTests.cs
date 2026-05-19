using MonoMod.Utils;
using System.Reflection;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class EdgeCaseTests
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(EdgeCaseTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        [Fact]
        public void CharLocalHighValueTest()
        {
            TestHelper(nameof(CharLocalHighValue));
        }
        [Fact]
        public void CharLocalHighValue()
        {
            char c = '\uFFFE';
            Assert.Equal(65534, (int)c);
        }

        [Fact]
        public void CharLocalComparisonTest()
        {
            TestHelper(nameof(CharLocalComparison));
        }
        [Fact]
        public void CharLocalComparison()
        {
            char c = '\uFFFE';
            Assert.True(c == '\uFFFE');
        }

        [Fact]
        public void CharLocalLowValueTest()
        {
            TestHelper(nameof(CharLocalLowValue));
        }
        [Fact]
        public void CharLocalLowValue()
        {
            char c = '\u007F';
            Assert.Equal(127, (int)c);
        }

        [Fact]
        public void CharLocalMidValueTest()
        {
            TestHelper(nameof(CharLocalMidValue));
        }
        [Fact]
        public void CharLocalMidValue()
        {
            char c = '\u8000';
            Assert.Equal(32768, (int)c);
        }

        [Fact]
        public void CharStoreLoadRoundtripTest()
        {
            TestHelper(nameof(CharStoreLoadRoundtrip));
        }
        [Fact]
        public void CharStoreLoadRoundtrip()
        {
            char c = 'A';
            c = '\uFFFD';
            Assert.Equal('\uFFFD', c);
        }

        [Fact]
        public void MultiDimArrayLengthTest()
        {
            TestHelper(nameof(MultiDimArrayLength));
        }
        [Fact]
        public void MultiDimArrayLength()
        {
            int[,] arr = new int[3, 4];
            Assert.Equal(12, arr.Length);
        }

        [Fact]
        public void IsInstNullTest()
        {
            TestHelper(nameof(IsInstNull));
        }
        [Fact]
        public void IsInstNull()
        {
            object? o = null;
            Assert.False(o is string);
        }

        [Fact]
        public void IsInstObjectTest()
        {
            TestHelper(nameof(IsInstObject));
        }
        [Fact]
        public void IsInstObject()
        {
            object o = "hello";
            Assert.True(o is string);
            Assert.False(o is int);
        }

        [Fact]
        public void UnboxAnyNullableHasValueTest()
        {
            TestHelper(nameof(UnboxAnyNullableHasValue));
        }
        [Fact]
        public void UnboxAnyNullableHasValue()
        {
            int? x = 42;
            object o = x!;
            int? y = (int?)o;
            Assert.Equal(42, y);
        }

        [Fact]
        public void UnboxAnyNullableNullTest()
        {
            TestHelper(nameof(UnboxAnyNullableNull));
        }
        [Fact]
        public void UnboxAnyNullableNull()
        {
            int? x = null;
            object? o = x;
            int? y = (int?)o!;
            Assert.Null(y);
        }

        [Fact]
        public void BoxCharTest()
        {
            TestHelper(nameof(BoxChar));
        }
        [Fact]
        public void BoxChar()
        {
            char c = '\uFFFF';
            object o = c;
            Assert.Equal('\uFFFF', (char)o);
        }

        [Fact]
        public void BoxNIntTest()
        {
            TestHelper(nameof(BoxNInt));
        }
        [Fact]
        public void BoxNInt()
        {
            nint v = -42;
            object o = v;
            Assert.Equal((nint)(-42), (nint)o);
        }

        [Fact]
        public void BoxNUIntTest()
        {
            TestHelper(nameof(BoxNUInt));
        }
        [Fact]
        public void BoxNUInt()
        {
            nuint v = 42;
            object o = v;
            Assert.Equal((nuint)42, (nuint)o);
        }

        [Fact]
        public void BoxEnumTest()
        {
            TestHelper(nameof(BoxEnum));
        }
        [Fact]
        public void BoxEnum()
        {
            DayOfWeek d = DayOfWeek.Friday;
            object o = d;
            Assert.Equal(DayOfWeek.Friday, (DayOfWeek)o);
        }

        [Fact]
        public void BoxBoolTrueTest()
        {
            TestHelper(nameof(BoxBoolTrue));
        }
        [Fact]
        public void BoxBoolTrue()
        {
            bool b = true;
            object o = b;
            Assert.True((bool)o);
        }

        [Fact]
        public void BoxBoolFalseTest()
        {
            TestHelper(nameof(BoxBoolFalse));
        }
        [Fact]
        public void BoxBoolFalse()
        {
            bool b = false;
            object o = b;
            Assert.False((bool)o);
        }

        [Fact]
        public void BoxUShortMaxTest()
        {
            TestHelper(nameof(BoxUShortMax));
        }
        [Fact]
        public void BoxUShortMax()
        {
            ushort v = 65535;
            object o = v;
            Assert.Equal((ushort)65535, (ushort)o);
        }

        [Fact]
        public void NewArrZeroLengthTest()
        {
            TestHelper(nameof(NewArrZeroLength));
        }
        [Fact]
        public void NewArrZeroLength()
        {
            int[] arr = new int[0];
            Assert.Empty(arr);
        }

        [Fact]
        public void LocallocZeroSizeTest()
        {
            TestHelper(nameof(LocallocZeroSize));
        }
        [Fact]
        public void LocallocZeroSize()
        {
            Span<byte> span = stackalloc byte[0];
            Assert.Equal(0, span.Length);
        }

        [Fact]
        public void CeqNullTest()
        {
            TestHelper(nameof(CeqNull));
        }
        [Fact]
        public void CeqNull()
        {
            object? a = null;
            object? b = null;
            Assert.True(a == b);
        }

        [Fact]
        public void CeqObjectSameReferenceTest()
        {
            TestHelper(nameof(CeqObjectSameReference));
        }
        [Fact]
        public void CeqObjectSameReference()
        {
            object a = new();
            object b = a;
            Assert.True(a == b);
        }

        [Fact]
        public void CeqObjectDifferentReferenceTest()
        {
            TestHelper(nameof(CeqObjectDifferentReference));
        }
        [Fact]
        public void CeqObjectDifferentReference()
        {
            object a = new();
            object b = new();
            Assert.False(a == b);
        }

        [Fact]
        public void StructInitobjDefaultTest()
        {
            TestHelper(nameof(StructInitobjDefault));
        }
        [Fact]
        public void StructInitobjDefault()
        {
            SampleLarge s = default;
            Assert.Equal(0, s.A);
            Assert.Equal(0, s.B);
            Assert.Equal(0, s.C);
            Assert.Equal(0, s.D);
        }

        [Fact]
        public void StructCpobjRoundtripTest()
        {
            TestHelper(nameof(StructCpobjRoundtrip));
        }
        [Fact]
        public void StructCpobjRoundtrip()
        {
            SampleLarge src = new() { A = 1, B = 2, C = 3, D = 4 };
            SampleLarge dst = src;
            Assert.Equal(1, dst.A);
            Assert.Equal(2, dst.B);
            Assert.Equal(3, dst.C);
            Assert.Equal(4, dst.D);
        }

        [Fact]
        public void LdelemFromEmptyArrayThrowsTest()
        {
            TestHelper(nameof(LdelemFromEmptyArrayThrows));
        }
        [Fact]
        public void LdelemFromEmptyArrayThrows()
        {
            int[] arr = new int[0];
            try
            {
                _ = arr[0];
                Assert.True(false);
            }
            catch (IndexOutOfRangeException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void StelemIntoEmptyArrayThrowsTest()
        {
            TestHelper(nameof(StelemIntoEmptyArrayThrows));
        }
        [Fact]
        public void StelemIntoEmptyArrayThrows()
        {
            int[] arr = new int[0];
            try
            {
                arr[0] = 1;
                Assert.True(false);
            }
            catch (IndexOutOfRangeException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void CeqFloatNaNTest()
        {
            TestHelper(nameof(CeqFloatNaN));
        }
        [Fact]
        public void CeqFloatNaN()
        {
            float a = float.NaN;
            float b = float.NaN;
            Assert.False(a == b);
        }

        [Fact]
        public void CgtFloatNaNTest()
        {
            TestHelper(nameof(CgtFloatNaN));
        }
        [Fact]
        public void CgtFloatNaN()
        {
            float a = float.NaN;
            float b = 1.0f;
            Assert.False(a > b);
        }

        [Fact]
        public void CltFloatNaNTest()
        {
            TestHelper(nameof(CltFloatNaN));
        }
        [Fact]
        public void CltFloatNaN()
        {
            float a = float.NaN;
            float b = 1.0f;
            Assert.False(a < b);
        }

        [Fact]
        public void SwitchWithAllCasesTest()
        {
            TestHelper(nameof(SwitchWithAllCases));
        }
        [Fact]
        public void SwitchWithAllCases()
        {
            int result = 0;
            int x = 2;
            switch (x)
            {
                case 0: result = 10; break;
                case 1: result = 20; break;
                case 2: result = 30; break;
                case 3: result = 40; break;
                default: result = 50; break;
            }
            Assert.Equal(30, result);
        }

        [Fact]
        public void SwitchDefaultTest()
        {
            TestHelper(nameof(SwitchDefault));
        }
        [Fact]
        public void SwitchDefault()
        {
            int result = 0;
            int x = 99;
            switch (x)
            {
                case 0: result = 10; break;
                case 1: result = 20; break;
                default: result = 50; break;
            }
            Assert.Equal(50, result);
        }

        [Fact]
        public void DivIntByZeroThrowsTest()
        {
            TestHelper(nameof(DivIntByZeroThrows));
        }
        [Fact]
        public void DivIntByZeroThrows()
        {
            try
            {
                int a = 1;
                int b = 0;
                _ = a / b;
                Assert.True(false);
            }
            catch (DivideByZeroException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void RemIntByZeroThrowsTest()
        {
            TestHelper(nameof(RemIntByZeroThrows));
        }
        [Fact]
        public void RemIntByZeroThrows()
        {
            try
            {
                int a = 1;
                int b = 0;
                _ = a % b;
                Assert.True(false);
            }
            catch (DivideByZeroException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void DivDoubleByZeroTest()
        {
            TestHelper(nameof(DivDoubleByZero));
        }
        [Fact]
        public void DivDoubleByZero()
        {
            double a = 1.0;
            double b = 0.0;
            double r = a / b;
            Assert.True(double.IsInfinity(r));
        }

        [Fact]
        public void RemDoubleByZeroTest()
        {
            TestHelper(nameof(RemDoubleByZero));
        }
        [Fact]
        public void RemDoubleByZero()
        {
            double a = 1.0;
            double b = 0.0;
            double r = a % b;
            Assert.True(double.IsNaN(r));
        }

        [Fact]
        public void LdcR4MinValueTest()
        {
            TestHelper(nameof(LdcR4MinValue));
        }
        [Fact]
        public void LdcR4MinValue()
        {
            float f = float.MinValue;
            Assert.True(f < 0);
        }

        [Fact]
        public void LdcR4MaxValueTest()
        {
            TestHelper(nameof(LdcR4MaxValue));
        }
        [Fact]
        public void LdcR4MaxValue()
        {
            float f = float.MaxValue;
            Assert.True(f > 0);
        }

        [Fact]
        public void LdlocStlocMultipleTypesTest()
        {
            TestHelper(nameof(LdlocStlocMultipleTypes));
        }
        [Fact]
        public void LdlocStlocMultipleTypes()
        {
            int a = 10;
            long b = 20;
            float c = 3.14f;
            double d = 2.718;
            Assert.Equal(10, a);
            Assert.Equal(20, b);
            Assert.Equal(3.14f, c, 0.001f);
            Assert.Equal(2.718, d, 0.001);
        }

        [Fact]
        public void NegateIntMinValueTest()
        {
            TestHelper(nameof(NegateIntMinValue));
        }
        [Fact]
        public void NegateIntMinValue()
        {
            int x = int.MinValue;
            int y = -x;
            Assert.Equal(int.MinValue, y);
        }

        [Fact]
        public void AddOvfThrowsTest()
        {
            TestHelper(nameof(AddOvfThrows));
        }
        [Fact]
        public void AddOvfThrows()
        {
            try
            {
                int x = int.MaxValue;
                int y = 1;
                _ = checked(x + y);
                Assert.True(false);
            }
            catch (OverflowException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void SubOvfThrowsTest()
        {
            TestHelper(nameof(SubOvfThrows));
        }
        [Fact]
        public void SubOvfThrows()
        {
            try
            {
                int x = int.MinValue;
                int y = 1;
                _ = checked(x - y);
                Assert.True(false);
            }
            catch (OverflowException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void MulOvfThrowsTest()
        {
            TestHelper(nameof(MulOvfThrows));
        }
        [Fact]
        public void MulOvfThrows()
        {
            try
            {
                int x = int.MaxValue;
                int y = 2;
                _ = checked(x * y);
                Assert.True(false);
            }
            catch (OverflowException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void ConstrainedCallvirtTest()
        {
            TestHelper(nameof(ConstrainedCallvirt));
        }
        [Fact]
        public void ConstrainedCallvirt()
        {
            int x = 42;
            IComparable<int> ic = x;
            int result = ic.CompareTo(42);
            Assert.Equal(0, result);
        }

        [Fact]
        public void ConvOvfI1MaxTest()
        {
            TestHelper(nameof(ConvOvfI1Max));
        }
        [Fact]
        public void ConvOvfI1Max()
        {
            int x = 127;
            sbyte y = checked((sbyte)x);
            Assert.Equal(127, y);
        }

        [Fact]
        public void ConvOvfI1OverflowTest()
        {
            TestHelper(nameof(ConvOvfI1Overflow));
        }
        [Fact]
        public void ConvOvfI1Overflow()
        {
            try
            {
                int x = 128;
                _ = checked((sbyte)x);
                Assert.True(false);
            }
            catch (OverflowException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void ConvOvfU1MaxTest()
        {
            TestHelper(nameof(ConvOvfU1Max));
        }
        [Fact]
        public void ConvOvfU1Max()
        {
            int x = 255;
            byte y = checked((byte)x);
            Assert.Equal(255, y);
        }

        [Fact]
        public void ConvOvfU1OverflowNegativeTest()
        {
            TestHelper(nameof(ConvOvfU1OverflowNegative));
        }
        [Fact]
        public void ConvOvfU1OverflowNegative()
        {
            try
            {
                int x = -1;
                _ = checked((byte)x);
                Assert.True(false);
            }
            catch (OverflowException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void LdargaAndStindTest()
        {
            TestHelper(nameof(LdargaAndStind));
        }
        [Fact]
        public void LdargaAndStind()
        {
            int x = 10;
            MutateByRef(ref x);
            Assert.Equal(20, x);
        }
        static void MutateByRef(ref int x)
        {
            x = 20;
        }

        [Fact]
        public void StargParamMutationTest()
        {
            TestHelper(nameof(StargParamMutation));
        }
        [Fact]
        public void StargParamMutation()
        {
            long val = 0;
            SetLongParam(ref val, 12345);
            Assert.Equal(12345, val);
        }
        static void SetLongParam(ref long target, long value)
        {
            target = value;
        }

        [Fact]
        public void InitblkNonZeroTest()
        {
            TestHelper(nameof(InitblkNonZero));
        }
        [Fact]
        public void InitblkNonZero()
        {
            Span<byte> buf = stackalloc byte[8];
            buf.Fill(0xAB);
            Assert.Equal((byte)0xAB, buf[0]);
            Assert.Equal((byte)0xAB, buf[7]);
        }

        [Fact]
        public void CltUnMaxValuesTest()
        {
            TestHelper(nameof(CltUnMaxValues));
        }
        [Fact]
        public void CltUnMaxValues()
        {
            uint a = uint.MaxValue;
            uint b = 0;
            Assert.False(a < b);
            Assert.True(b < a);
        }

        [Fact]
        public void CgtUnMaxValuesTest()
        {
            TestHelper(nameof(CgtUnMaxValues));
        }
        [Fact]
        public void CgtUnMaxValues()
        {
            uint a = uint.MaxValue;
            uint b = 0;
            Assert.True(a > b);
            Assert.False(b > a);
        }

        [Fact]
        public void StlocByteMinMaxTest()
        {
            TestHelper(nameof(StlocByteMinMax));
        }
        [Fact]
        public void StlocByteMinMax()
        {
            byte a = byte.MinValue;
            byte b = byte.MaxValue;
            a = b;
            Assert.Equal(byte.MaxValue, a);
        }

        [Fact]
        public void LdlocByteMinMaxTest()
        {
            TestHelper(nameof(LdlocByteMinMax));
        }
        [Fact]
        public void LdlocByteMinMax()
        {
            byte a = byte.MinValue;
            byte b = byte.MaxValue;
            byte c = a;
            byte d = b;
            Assert.Equal((byte)0, c);
            Assert.Equal((byte)255, d);
        }

        struct SampleLarge
        {
            public int A, B, C, D;
        }
    }
}
