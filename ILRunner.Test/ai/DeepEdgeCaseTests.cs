using MonoMod.Utils;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class DeepEdgeCaseTests
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(DeepEdgeCaseTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        [Fact]
        public void ShortMinValueRoundtripTest()
        {
            TestHelper(nameof(ShortMinValueRoundtrip));
        }
        [Fact]
        public void ShortMinValueRoundtrip()
        {
            short a = short.MinValue;
            int b = a;
            Assert.Equal(-32768, b);
        }

        [Fact]
        public void ShortMaxValueRoundtripTest()
        {
            TestHelper(nameof(ShortMaxValueRoundtrip));
        }
        [Fact]
        public void ShortMaxValueRoundtrip()
        {
            short a = short.MaxValue;
            int b = a;
            Assert.Equal(32767, b);
        }

        [Fact]
        public void UShortMaxValueRoundtripTest()
        {
            TestHelper(nameof(UShortMaxValueRoundtrip));
        }
        [Fact]
        public void UShortMaxValueRoundtrip()
        {
            ushort a = ushort.MaxValue;
            int b = a;
            Assert.Equal(65535, b);
        }

        [Fact]
        public void SByteMinValueRoundtripTest()
        {
            TestHelper(nameof(SByteMinValueRoundtrip));
        }
        [Fact]
        public void SByteMinValueRoundtrip()
        {
            sbyte a = sbyte.MinValue;
            int b = a;
            Assert.Equal(-128, b);
        }

        [Fact]
        public void ByteMaxValueRoundtripTest()
        {
            TestHelper(nameof(ByteMaxValueRoundtrip));
        }
        [Fact]
        public void ByteMaxValueRoundtrip()
        {
            byte a = byte.MaxValue;
            int b = a;
            Assert.Equal(255, b);
        }

        [Fact]
        public void BoolTrueRoundtripTest()
        {
            TestHelper(nameof(BoolTrueRoundtrip));
        }
        [Fact]
        public void BoolTrueRoundtrip()
        {
            bool a = true;
            bool b = a;
            Assert.True(b);
        }

        [Fact]
        public void BoolFalseRoundtripTest()
        {
            TestHelper(nameof(BoolFalseRoundtrip));
        }
        [Fact]
        public void BoolFalseRoundtrip()
        {
            bool a = false;
            bool b = a;
            Assert.False(b);
        }

        [Fact]
        public void ULongMaxRoundtripTest()
        {
            TestHelper(nameof(ULongMaxRoundtrip));
        }
        [Fact]
        public void ULongMaxRoundtrip()
        {
            ulong a = ulong.MaxValue;
            ulong b = a;
            Assert.Equal(ulong.MaxValue, b);
        }

        [Fact]
        public void UIntMaxRoundtripTest()
        {
            TestHelper(nameof(UIntMaxRoundtrip));
        }
        [Fact]
        public void UIntMaxRoundtrip()
        {
            uint a = uint.MaxValue;
            uint b = a;
            Assert.Equal(uint.MaxValue, b);
        }

        [Fact]
        public void NUIntMaxRoundtripTest()
        {
            TestHelper(nameof(NUIntMaxRoundtrip));
        }
        [Fact]
        public void NUIntMaxRoundtrip()
        {
            nuint a = nuint.MaxValue;
            nuint b = a;
            Assert.Equal(nuint.MaxValue, b);
        }

        [Fact]
        public void NIntMinMaxRoundtripTest()
        {
            TestHelper(nameof(NIntMinMaxRoundtrip));
        }
        [Fact]
        public void NIntMinMaxRoundtrip()
        {
            nint a = nint.MinValue;
            nint b = a;
            Assert.Equal(nint.MinValue, b);
        }

        [Fact]
        public void NegateLongMinValueNoOverflowTest()
        {
            TestHelper(nameof(NegateLongMinValueNoOverflow));
        }
        [Fact]
        public void NegateLongMinValueNoOverflow()
        {
            long x = long.MinValue;
            long y = -x;
            Assert.Equal(long.MinValue, y);
        }

        [Fact]
        public void AddOvfUnUIntBoundaryTest()
        {
            TestHelper(nameof(AddOvfUnUIntBoundary));
        }
        [Fact]
        public void AddOvfUnUIntBoundary()
        {
            uint a = uint.MaxValue;
            uint b = 0;
            uint c = unchecked(a + b);
            Assert.Equal(uint.MaxValue, c);
        }

        [Fact]
        public void AddOvfUnUIntOverflowTest()
        {
            TestHelper(nameof(AddOvfUnUIntOverflow));
        }
        [Fact]
        public void AddOvfUnUIntOverflow()
        {
            try
            {
                uint a = uint.MaxValue;
                uint b = 1;
                _ = checked(a + b);
                Assert.True(false);
            }
            catch (OverflowException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void SubOvfUnUIntBoundaryTest()
        {
            TestHelper(nameof(SubOvfUnUIntBoundary));
        }
        [Fact]
        public void SubOvfUnUIntBoundary()
        {
            uint a = 0;
            uint b = 0;
            uint c = unchecked(a - b);
            Assert.Equal(0u, c);
        }

        [Fact]
        public void SubOvfUnUIntOverflowTest()
        {
            TestHelper(nameof(SubOvfUnUIntOverflow));
        }
        [Fact]
        public void SubOvfUnUIntOverflow()
        {
            try
            {
                uint a = 0;
                uint b = 1;
                _ = checked(a - b);
                Assert.True(false);
            }
            catch (OverflowException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void DivUnUIntTest()
        {
            TestHelper(nameof(DivUnUInt));
        }
        [Fact]
        public void DivUnUInt()
        {
            uint a = 100;
            uint b = 3;
            uint c = a / b;
            Assert.Equal(33u, c);
        }

        [Fact]
        public void DivUnULongTest()
        {
            TestHelper(nameof(DivUnULong));
        }
        [Fact]
        public void DivUnULong()
        {
            ulong a = 100;
            ulong b = 3;
            ulong c = a / b;
            Assert.Equal(33ul, c);
        }

        [Fact]
        public void RemUnUIntTest()
        {
            TestHelper(nameof(RemUnUInt));
        }
        [Fact]
        public void RemUnUInt()
        {
            uint a = 100;
            uint b = 3;
            uint c = a % b;
            Assert.Equal(1u, c);
        }

        [Fact]
        public void RemUnULongTest()
        {
            TestHelper(nameof(RemUnULong));
        }
        [Fact]
        public void RemUnULong()
        {
            ulong a = 100;
            ulong b = 3;
            ulong c = a % b;
            Assert.Equal(1ul, c);
        }

        [Fact]
        public void ConvOvfIUnBoundaryTest()
        {
            TestHelper(nameof(ConvOvfIUnBoundary));
        }
        [Fact]
        public void ConvOvfIUnBoundary()
        {
            ulong a = (ulong)nint.MaxValue;
            nint b = checked((nint)a);
            Assert.Equal(nint.MaxValue, b);
        }

        [Fact]
        public void ConvOvfIUnOverflowTest()
        {
            TestHelper(nameof(ConvOvfIUnOverflow));
        }
        [Fact]
        public void ConvOvfIUnOverflow()
        {
            try
            {
                ulong a = (ulong)nint.MaxValue + 1;
                _ = checked((nint)a);
                Assert.True(false);
            }
            catch (OverflowException)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void ConvOvfUUnBoundaryTest()
        {
            TestHelper(nameof(ConvOvfUUnBoundary));
        }
        [Fact]
        public void ConvOvfUUnBoundary()
        {
            ulong a = (ulong)nuint.MaxValue;
            nuint b = checked((nuint)a);
            Assert.Equal(nuint.MaxValue, b);
        }

        [Fact]
        public void LdobjStobjStructTest()
        {
            TestHelper(nameof(LdobjStobjStruct));
        }
        [Fact]
        public void LdobjStobjStruct()
        {
            StructWithFields s = new() { X = 42, Y = 99, Name = "hello" };
            StructWithFields t = s;
            Assert.Equal(42, t.X);
            Assert.Equal(99, t.Y);
            Assert.Equal("hello", t.Name);
        }

        [Fact]
        public void StructFieldAccessOnArrayElementTest()
        {
            TestHelper(nameof(StructFieldAccessOnArrayElement));
        }
        [Fact]
        public void StructFieldAccessOnArrayElement()
        {
            StructWithFields[] arr = new StructWithFields[1];
            arr[0] = new StructWithFields { X = 7, Y = 13, Name = "test" };
            Assert.Equal(7, arr[0].X);
            Assert.Equal(13, arr[0].Y);
            Assert.Equal("test", arr[0].Name);
        }

        [Fact]
        public void ModifyStructArrayElementTest()
        {
            TestHelper(nameof(ModifyStructArrayElement));
        }
        [Fact]
        public void ModifyStructArrayElement()
        {
            StructWithFields[] arr = new StructWithFields[1];
            arr[0].X = 5;
            arr[0].Y = 10;
            Assert.Equal(5, arr[0].X);
            Assert.Equal(10, arr[0].Y);
        }

        [Fact]
        public void ReturnFromTryFinallyValuePreserveTest()
        {
            TestHelper(nameof(ReturnFromTryFinallyValuePreserve));
        }
        [Fact]
        public void ReturnFromTryFinallyValuePreserve()
        {
            int x = 0;
            int result = 0;
            try
            {
                x = 42;
                result = x;
                return;
            }
            finally
            {
                Assert.Equal(42, result);
            }
        }

        [Fact]
        public void RethrowSameExceptionObjectTest()
        {
            TestHelper(nameof(RethrowSameExceptionObject));
        }
        [Fact]
        public void RethrowSameExceptionObject()
        {
            var ex = new InvalidOperationException("rex");
            try
            {
                throw ex;
            }
            catch (InvalidOperationException caught) when (caught == ex)
            {
                Assert.True(true);
            }
        }

        [Fact]
        public void FilterRunsBeforeCatchTest()
        {
            TestHelper(nameof(FilterRunsBeforeCatch));
        }
        [Fact]
        public void FilterRunsBeforeCatch()
        {
            int phase = 0;
            try { throw new Exception(); }
            catch (Exception) when ((phase = 1) > 0) { phase = 2; }
            Assert.Equal(2, phase);
        }

        [Fact]
        public void LeaveFromTryWithNestedHandlerTest()
        {
            TestHelper(nameof(LeaveFromTryWithNestedHandler));
        }
        [Fact]
        public void LeaveFromTryWithNestedHandler()
        {
            int phase = 0;
            try
            {
                try
                {
                    phase = 1;
                }
                finally
                {
                    phase = 2;
                }
                phase = 3;
            }
            finally
            {
                phase = phase + 10;
            }
            Assert.Equal(13, phase);
        }

        [Fact]
        public void CatchAndRethrowPreservesStackTest()
        {
            TestHelper(nameof(CatchAndRethrowPreservesStack));
        }
        [Fact]
        public void CatchAndRethrowPreservesStack()
        {
            var ex = new InvalidOperationException("original");
            try
            {
                try { throw ex; }
                catch (InvalidOperationException) { throw; }
            }
            catch (InvalidOperationException caught)
            {
                Assert.Same(ex, caught);
            }
        }

        [Fact]
        public void LargeStructCpobjTest()
        {
            TestHelper(nameof(LargeStructCpobj));
        }
        [Fact]
        public void LargeStructCpobj()
        {
            LargeStruct a = new() { A = 1, B = 2, C = 3, D = 4, E = 5, F = 6, G = 7, H = 8 };
            LargeStruct b = a;
            Assert.Equal(1, b.A);
            Assert.Equal(8, b.H);
        }

        struct LargeStruct
        {
            public long A, B, C, D, E, F, G, H;
        }

        struct StructWithFields
        {
            public int X;
            public int Y;
            public string? Name;
        }
    }
}
