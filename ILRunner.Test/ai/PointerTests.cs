using MonoMod.Utils;
using System.Runtime.CompilerServices;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class PointerTests
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(PointerTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        [Fact]
        public unsafe void PointerLoadTest()
        {
            TestHelper(nameof(PointerLoad));
        }
        [Fact]
        public unsafe void PointerLoad()
        {
            int i32 = -42; int* pi = &i32; Assert.Equal(-42, *pi);
            uint u32 = 0xDEADBEEF; uint* pu = &u32; Assert.Equal(0xDEADBEEFu, *pu);
            long i64 = 0x12345678ABCD; long* pl = &i64; Assert.Equal(0x12345678ABCD, *pl);
            short i16 = -12345; short* ps = &i16; Assert.Equal(-12345, *ps);
            ushort u16 = 0xFACE; ushort* pus = &u16; Assert.Equal(0xFACE, *pus);
            sbyte i8 = -100; sbyte* psb = &i8; Assert.Equal(-100, *psb);
            byte u8 = 200; byte* pbu = &u8; Assert.Equal(200, *pbu);
            nint ni = 99999; nint* pn = &ni; Assert.Equal(99999, *pn);
            float f = 3.14f; float* pf = &f; Assert.Equal(3.14f, *pf, 4);
            double d = 1.41421356; double* pd = &d; Assert.Equal(1.41421356, *pd, 10);
        }

        [Fact]
        public unsafe void PointerStoreTest()
        {
            TestHelper(nameof(PointerStore));
        }
        [Fact]
        public unsafe void PointerStore()
        {
            int x = 0; int* px = &x; *px = 42; Assert.Equal(42, x);
            long l = 0; long* pl = &l; *pl = -999; Assert.Equal(-999, l);
            short s = 0; short* ps = &s; *ps = -777; Assert.Equal(-777, s);
            float f = 0; float* pf = &f; *pf = 9.81f; Assert.Equal(9.81f, f, 4);
            double d = 0; double* pd = &d; *pd = 2.71828; Assert.Equal(2.71828, d, 10);
        }

        [Fact]
        public unsafe void NativeIntStoreTest()
        {
            TestHelper(nameof(NativeIntStore));
        }
        [Fact]
        public unsafe void NativeIntStore()
        {
            nint ni = 0; nint* pn = &ni; *pn = 12345; Assert.Equal(12345, ni);
        }

        [Fact]
        public void ByRefObjectReadWriteTest()
        {
            TestHelper(nameof(ByRefObjectReadWrite));
        }
        [Fact]
        public void ByRefObjectReadWrite()
        {
            string[] arr = ["alpha", "beta"];
            ref string r = ref arr[0];
            string copy = r;
            Assert.Equal("alpha", copy);
            r = "gamma";
            Assert.Equal("gamma", arr[0]);
        }

        [Fact]
        public unsafe void CopyAndInitBlockTest()
        {
            TestHelper(nameof(CopyAndInitBlock));
        }
        [Fact]
        public unsafe void CopyAndInitBlock()
        {
            int* src = stackalloc int[4] { 10, 20, 30, 40 };
            long* dst = stackalloc long[2];
            Unsafe.CopyBlock(dst, src, 16);
            Assert.Equal(10L + 20L * uint.MaxValue + 20, dst[0]);
            Assert.Equal(30L + 40L * uint.MaxValue + 40, dst[1]);

            byte* buf = stackalloc byte[8];
            Unsafe.InitBlock(buf, 0x7F, 8);
            Assert.Equal(0x7F, buf[0]);
            Assert.Equal(0x7F, buf[7]);
        }

        [Fact]
        public void BitwiseAndOrXorTest()
        {
            TestHelper(nameof(BitwiseAndOrXor));
        }
        [Fact]
        public void BitwiseAndOrXor()
        {
            int a = 0b1100; int b = 0b1010;
            Assert.Equal(0b1000, a & b);
            Assert.Equal(0b1110, a | b);
            Assert.Equal(0b0110, a ^ b);

            long la = 0xF0F0F0F0; long lb = 0x0F0F0F0F;
            Assert.Equal(0x00000000, la & lb);
            Assert.Equal(0xFFFFFFFF, la | lb);
            Assert.Equal(0xFFFFFFFF, la ^ lb);
        }

        [Fact]
        public void ShiftTest()
        {
            TestHelper(nameof(Shift));
        }
        [Fact]
        public void Shift()
        {
            int sh1 = 1; int sh3 = 3;
            Assert.Equal(8, sh1 << sh3);
            int sh8 = 8; int sh3b = 3;
            Assert.Equal(1, sh8 >> sh3b);
            int shNeg16 = -16; int sh3c = 3;
            Assert.Equal(-2, shNeg16 >> sh3c);
            long shl1 = 1L; int shl8 = 8;
            Assert.Equal(256L, shl1 << shl8);
            long shl16 = 16L; int shl2 = 2;
            Assert.Equal(4L, shl16 >> shl2);
            uint shu = 0b00111100u; int shu4 = 4;
            Assert.Equal(0b0011, unchecked((int)(shu >> shu4)));
        }

        [Fact]
        public void NegateNotTest()
        {
            TestHelper(nameof(NegateNot));
        }
        [Fact]
        public void NegateNot()
        {
            int nn42 = 42;
            Assert.Equal(-42, -nn42);
            int nnNeg99 = -99;
            Assert.Equal(99, -nnNeg99);
            int nn0b1010 = 0b1010;
            Assert.Equal(~0b1010, ~nn0b1010);
            uint nn0 = 0u;
            Assert.Equal(0xFFFFFFFFu, ~nn0);
            long l = 0x0F0F0F0F;
            Assert.Equal(~0x0F0F0F0FL, ~l);
        }

        [Fact]
        public unsafe void AllPointerOpsCombinedTest()
        {
            TestHelper(nameof(AllPointerOpsCombined));
        }
        [Fact]
        public unsafe void AllPointerOpsCombined()
        {
            int a = 10; int b = 20;
            int* pa = &a; int* pb = &b;
            Assert.Equal(10, *pa);
            Assert.Equal(20, *pb);
            *pa = *pa + *pb;
            Assert.Equal(30, a);

            long la = 100; long lb = 200;
            long* pla = &la; long* plb = &lb;
            Assert.Equal(100L, *pla);
            *pla = *pla ^ *plb;
            Assert.Equal(172L, la);

            float f = 1.5f; float g = 2.5f;
            float* pf = &f; float* pg = &g;
            *pf = *pf * *pg;
            Assert.Equal(3.75f, f, 4);

            double dx = 10.0; double dy = 3.0;
            double* pdx = &dx; double* pdy = &dy;
            *pdx = *pdx / *pdy;
            Assert.Equal(3.3333333333333335, dx, 10);
        }
    }
}
