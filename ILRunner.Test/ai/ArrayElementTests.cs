using MonoMod.Utils;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class ArrayElementTests
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(ArrayElementTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        [Fact]
        public void IntegerArrayTest()
        {
            TestHelper(nameof(IntegerArray));
        }
        [Fact]
        public void IntegerArray()
        {
            int[] arr = [10, 20, 30, 40, 50];
            Assert.Equal(10, arr[0]);
            Assert.Equal(30, arr[2]);
            Assert.Equal(50, arr[4]);
            arr[1] = 99;
            Assert.Equal(99, arr[1]);
        }

        [Fact]
        public void ByteArrayTest()
        {
            TestHelper(nameof(ByteArray));
        }
        [Fact]
        public void ByteArray()
        {
            byte[] arr = [1, 2, 3, 4, 5];
            Assert.Equal(1, arr[0]);
            Assert.Equal(5, arr[4]);
            arr[2] = 200;
            Assert.Equal(200, arr[2]);
        }

        [Fact]
        public void SByteArrayTest()
        {
            TestHelper(nameof(SByteArray));
        }
        [Fact]
        public void SByteArray()
        {
            sbyte[] arr = [-10, -20, 0, 30, 127];
            Assert.Equal(-10, arr[0]);
            Assert.Equal(127, arr[4]);
            arr[1] = -50;
            Assert.Equal(-50, arr[1]);
        }

        [Fact]
        public void ShortArrayTest()
        {
            TestHelper(nameof(ShortArray));
        }
        [Fact]
        public void ShortArray()
        {
            short[] arr = [-30000, -100, 0, 20000, 32767];
            Assert.Equal(-30000, arr[0]);
            Assert.Equal(32767, arr[4]);
            arr[3] = -9999;
            Assert.Equal(-9999, arr[3]);
        }

        [Fact]
        public void UShortArrayTest()
        {
            TestHelper(nameof(UShortArray));
        }
        [Fact]
        public void UShortArray()
        {
            ushort[] arr = [0, 1000, 30000, 65535];
            Assert.Equal(0, arr[0]);
            Assert.Equal(65535, arr[3]);
            arr[1] = 50000;
            Assert.Equal(50000, arr[1]);
        }

        [Fact]
        public void UIntArrayTest()
        {
            TestHelper(nameof(UIntArray));
        }
        [Fact]
        public void UIntArray()
        {
            uint[] arr = [0u, 100u, 3000000000u];
            Assert.Equal(0u, arr[0]);
            Assert.Equal(3000000000u, arr[2]);
            arr[1] = 0xDEADBEEFu;
            Assert.Equal(0xDEADBEEFu, arr[1]);
        }

        [Fact]
        public void LongArrayTest()
        {
            TestHelper(nameof(LongArray));
        }
        [Fact]
        public void LongArray()
        {
            long[] arr = [0L, 1234567890123L, -9999999999L];
            Assert.Equal(0L, arr[0]);
            Assert.Equal(-9999999999L, arr[2]);
            arr[1] = 888888888888L;
            Assert.Equal(888888888888L, arr[1]);
        }

        [Fact]
        public void FloatArrayTest()
        {
            TestHelper(nameof(FloatArray));
        }
        [Fact]
        public void FloatArray()
        {
            float[] arr = [1.1f, 2.2f, 3.3f];
            Assert.Equal(1.1f, arr[0], 4);
            Assert.Equal(3.3f, arr[2], 4);
            arr[1] = 9.9f;
            Assert.Equal(9.9f, arr[1], 4);
        }

        [Fact]
        public void DoubleArrayTest()
        {
            TestHelper(nameof(DoubleArray));
        }
        [Fact]
        public void DoubleArray()
        {
            double[] arr = [0.5, 1.5, 2.5];
            Assert.Equal(0.5, arr[0], 10);
            Assert.Equal(2.5, arr[2], 10);
            arr[1] = 99.9;
            Assert.Equal(99.9, arr[1], 10);
        }

        [Fact]
        public void NIntArrayTest()
        {
            TestHelper(nameof(NIntArray));
        }
        [Fact]
        public void NIntArray()
        {
            nint[] arr = [1, 2, 9999];
            Assert.Equal(1, arr[0]);
            Assert.Equal(9999, arr[2]);
            arr[1] = 5555;
            Assert.Equal(5555, arr[1]);
        }

        [Fact]
        public void RefArrayTest()
        {
            TestHelper(nameof(RefArray));
        }
        [Fact]
        public void RefArray()
        {
            string[] arr = ["one", "two", "three"];
            Assert.Equal("one", arr[0]);
            Assert.Equal("three", arr[2]);
            arr[1] = "modified";
            Assert.Equal("modified", arr[1]);

            object[] objArr = [42, "hello", true];
            Assert.Equal(42, objArr[0]);
            Assert.Equal("hello", objArr[1]);
            Assert.Equal(true, objArr[2]);
            objArr[0] = 999;
            Assert.Equal(999, objArr[0]);
        }

        [Fact]
        public void StructArrayTest()
        {
            TestHelper(nameof(StructArray));
        }
        [Fact]
        public void StructArray()
        {
            var arr = new ArrayPoint[3];
            arr[0] = new ArrayPoint(1, 10);
            arr[1] = new ArrayPoint(2, 20);
            arr[2] = new ArrayPoint(3, 30);
            Assert.Equal(1, arr[0].X);
            Assert.Equal(30, arr[2].Y);
            arr[0] = new ArrayPoint(99, 100);
            Assert.Equal(99, arr[0].X);
        }

        [Fact]
        public void ArrayLengthTest()
        {
            TestHelper(nameof(ArrayLength));
        }
        [Fact]
        public void ArrayLength()
        {
            int[] arr = new int[25];
            Assert.Equal(25, arr.Length);
            byte[] barr = new byte[100];
            Assert.Equal(100, barr.Length);
            string[] sarr = new string[7];
            Assert.Equal(7, sarr.Length);
        }

        [Fact]
        public void NewArrayMultiTypeTest()
        {
            TestHelper(nameof(NewArrayMultiType));
        }
        [Fact]
        public void NewArrayMultiType()
        {
            byte[] ba = new byte[10];
            Assert.Equal(10, ba.Length);
            short[] sa = new short[20];
            Assert.Equal(20, sa.Length);
            long[] la = new long[5];
            Assert.Equal(5, la.Length);
            float[] fa = new float[8];
            Assert.Equal(8, fa.Length);
            double[] da = new double[15];
            Assert.Equal(15, da.Length);
        }

        [Fact]
        public void ArrayElementRefTest()
        {
            TestHelper(nameof(ArrayElementRef));
        }
        [Fact]
        public void ArrayElementRef()
        {
            int[] arr = [5, 10, 15, 20];
            ref int r = ref arr[2];
            Assert.Equal(15, r);
            r = 999;
            Assert.Equal(999, arr[2]);
        }

        [Fact]
        public void AllArrayOpsCombinedTest()
        {
            TestHelper(nameof(AllArrayOpsCombined));
        }
        [Fact]
        public void AllArrayOpsCombined()
        {
            int[] vals = new int[6];
            for (int i = 0; i < vals.Length; i++) vals[i] = i * 10;
            Assert.Equal(0, vals[0]);
            Assert.Equal(20, vals[2]);
            Assert.Equal(50, vals[5]);

            string[] names = ["alice", "bob"];
            Assert.Equal(2, names.Length);
            ref string r = ref names[0];
            r = "charlie";
            Assert.Equal("charlie", names[0]);
            Assert.Equal("bob", names[1]);
        }
    }

    public struct ArrayPoint
    {
        public int X; public int Y;
        public ArrayPoint(int x, int y) { X = x; Y = y; }
    }
}
