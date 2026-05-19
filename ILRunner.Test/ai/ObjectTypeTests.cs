using MonoMod.Utils;
using System.Runtime.CompilerServices;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class ObjectTypeTests
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(ObjectTypeTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        [Fact]
        public void BoxUnboxTest()
        {
            TestHelper(nameof(BoxUnbox));
        }
        [Fact]
        public void BoxUnbox()
        {
            object boxed = 42;
            Assert.Equal(42, (int)boxed);
            Assert.Equal(42, (int)(object)42);

            object boxedLong = 999L;
            Assert.Equal(999L, (long)boxedLong);

            object boxedFloat = 3.14f;
            Assert.Equal(3.14f, (float)boxedFloat, 4);

            object boxedDouble = 2.718;
            Assert.Equal(2.718, (double)boxedDouble, 8);

            object boxedBool = true;
            Assert.True((bool)boxedBool);
        }

        [Fact]
        public void BoxUnboxStructTest()
        {
            TestHelper(nameof(BoxUnboxStruct));
        }
        [Fact]
        public void BoxUnboxStruct()
        {
            var pt = new SamplePoint(10, 20);
            object boxed = pt;
            var unboxed = (SamplePoint)boxed;
            Assert.Equal(10, unboxed.X);
            Assert.Equal(20, unboxed.Y);

            object boxed2 = new SamplePoint(100, 200);
            Assert.Equal(100, ((SamplePoint)boxed2).X);
        }

        [Fact]
        public void BoxNullableTest()
        {
            TestHelper(nameof(BoxNullable));
        }
        [Fact]
        public void BoxNullable()
        {
            int? nv = 42;
            object? boxed = nv;
            Assert.Equal(42, (int)boxed);

            int? empty = null;
            object? boxedNull = empty;
            Assert.Null(boxedNull);
        }

        [Fact]
        public void IsInstCastclassTest()
        {
            TestHelper(nameof(IsInstCastclass));
        }
        [Fact]
        public void IsInstCastclass()
        {
            object obj = "hello";
            Assert.True(obj is string);
            Assert.False(obj is int);
            Assert.Equal("hello", (string)obj);

            object intObj = 42;
            Assert.True(intObj is int);
            Assert.False(intObj is string);

            object? nullObj = null;
            Assert.False(nullObj is string);
            Assert.Null(nullObj as string);
        }

        [Fact]
        public void InitobjStructTest()
        {
            TestHelper(nameof(InitobjStruct));
        }
        [Fact]
        public void InitobjStruct()
        {
            SamplePoint pt = default;
            Assert.Equal(0, pt.X);
            Assert.Equal(0, pt.Y);

            SampleLarge sl = default;
            Assert.Equal(0, sl.A);
            Assert.Equal(0, sl.B);
            Assert.Equal(0, sl.C);
            Assert.Equal(0, sl.D);
        }

        [Fact]
        public void StructReadWriteTest()
        {
            TestHelper(nameof(StructReadWrite));
        }
        [Fact]
        public void StructReadWrite()
        {
            SamplePoint pt = new(5, 7);
            Assert.Equal(5, pt.X);
            Assert.Equal(7, pt.Y);
            pt.X = 99;
            pt.Y = 100;
            Assert.Equal(99, pt.X);
            Assert.Equal(100, pt.Y);
        }

        [Fact]
        public void StructCopyTest()
        {
            TestHelper(nameof(StructCopy));
        }
        [Fact]
        public void StructCopy()
        {
            var src = new SamplePoint(25, 75);
            var dst = src;
            Assert.Equal(25, dst.X);
            Assert.Equal(75, dst.Y);
            dst.X = 50;
            Assert.Equal(50, dst.X);
            Assert.Equal(25, src.X);
        }

        [Fact]
        public void LargeStructCopyTest()
        {
            TestHelper(nameof(LargeStructCopy));
        }
        [Fact]
        public void LargeStructCopy()
        {
            var src = new SampleLarge { A = 1, B = 2, C = 3, D = 4 };
            var dst = src;
            Assert.Equal(1, dst.A);
            Assert.Equal(2, dst.B);
            Assert.Equal(3, dst.C);
            Assert.Equal(4, dst.D);
            dst.A = 99;
            Assert.Equal(99, dst.A);
            Assert.Equal(1, src.A);
        }

        [Fact]
        public void SizeofTest()
        {
            TestHelper(nameof(Sizeof));
        }
        [Fact]
        public void Sizeof()
        {
            Assert.Equal(8, Unsafe.SizeOf<SamplePoint>());
            Assert.Equal(32, Unsafe.SizeOf<SampleLarge>());
            Assert.Equal(4, Unsafe.SizeOf<int>());
            Assert.Equal(8, Unsafe.SizeOf<long>());
            Assert.Equal(8, Unsafe.SizeOf<double>());
        }

        [Fact]
        public void LdtokenTest()
        {
            TestHelper(nameof(Ldtoken));
        }
        [Fact]
        public void Ldtoken()
        {
            var t = typeof(int);
            Assert.Equal(typeof(int), t);
            var t2 = typeof(string);
            Assert.Equal(typeof(string), t2);
        }

        public static int StaticTokenField = 42;
        static void StaticTokenMethod() { }

        [Fact]
        public void LdftnTest()
        {
            TestHelper(nameof(Ldftn));
        }
        [Fact]
        public void Ldftn()
        {
            Action a = StaticTokenMethod;
            Assert.NotNull(a);
            a();

            Func<int> f = () => 42;
            Assert.Equal(42, f());

            Action<string> log = Console.WriteLine;
            Assert.NotNull(log);
        }

        [Fact]
        public void LdvirtftnTest()
        {
            TestHelper(nameof(Ldvirtftn));
        }
        [Fact]
        public void Ldvirtftn()
        {
            BaseClass obj = new Derived();
            Func<string> f = obj.GetTypeName;
            Assert.Equal("derived", f());
        }

        [Fact]
        public void StructFieldAccessTest()
        {
            TestHelper(nameof(StructFieldAccess));
        }
        [Fact]
        public void StructFieldAccess()
        {
            SamplePoint pt = new(3, 9);
            Assert.Equal(3, pt.X);
            Assert.Equal(9, pt.Y);
            pt.Y = 27;
            Assert.Equal(27, pt.Y);
        }

        [Fact]
        public void CastclassInheritanceTest()
        {
            TestHelper(nameof(CastclassInheritance));
        }
        [Fact]
        public void CastclassInheritance()
        {
            object obj = new Derived();
            Assert.True(obj is BaseClass);
            Assert.True(obj is Derived);
            var d = (Derived)obj;
            Assert.Equal("derived", d.Name);
            var b = (BaseClass)obj;
            Assert.Equal("derived", b.GetTypeName());

            BaseClass realBase = new BaseClass();
            Assert.Equal("base", realBase.GetTypeName());

            bool threw = false;
            try { object o = new BaseClass(); _ = (Derived)o; } catch (InvalidCastException) { threw = true; }
            Assert.True(threw);
        }

        [Fact]
        public unsafe void StobjViaPointerTest()
        {
            TestHelper(nameof(StobjViaPointer));
        }
        [Fact]
        public unsafe void StobjViaPointer()
        {
            var value = new SamplePoint(3, 9);
            SamplePoint target = default;
            SamplePoint* ptr = &target;
            *ptr = value;
            Assert.Equal(3, target.X);
            Assert.Equal(9, target.Y);
        }

        [Fact]
        public unsafe void StobjViaPointerLargeStructTest()
        {
            TestHelper(nameof(StobjViaPointerLargeStruct));
        }
        [Fact]
        public unsafe void StobjViaPointerLargeStruct()
        {
            var value = new SampleLarge { A = 1, B = 2, C = 3, D = 4 };
            SampleLarge target = default;
            SampleLarge* ptr = &target;
            *ptr = value;
            Assert.Equal(1, target.A);
            Assert.Equal(2, target.B);
            Assert.Equal(3, target.C);
            Assert.Equal(4, target.D);
        }

        [Fact]
        public unsafe void LdobjViaPointerTest()
        {
            TestHelper(nameof(LdobjViaPointer));
        }
        [Fact]
        public unsafe void LdobjViaPointer()
        {
            var src = new SamplePoint(7, 14);
            SamplePoint* ptr = &src;
            SamplePoint copy = *ptr;
            Assert.Equal(7, copy.X);
            Assert.Equal(14, copy.Y);
        }
    }

    public struct SamplePoint
    {
        public int X; public int Y;
        public SamplePoint(int x, int y) { X = x; Y = y; }
    }

    public struct SampleLarge
    {
        public long A; public long B; public long C; public long D;
    }

    public class BaseClass
    {
        public virtual string GetTypeName() => "base";
    }

    public class Derived : BaseClass
    {
        public string Name => "derived";
        public override string GetTypeName() => "derived";
    }

    public class UnboxRefTests
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(UnboxRefTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        [Fact]
        public void UnboxRefTest()
        {
            TestHelper(nameof(UnboxRef));
        }
        [Fact]
        public void UnboxRef()
        {
            object boxed = 42;
            ref int unboxed = ref Unsafe.Unbox<int>(boxed);
            Assert.Equal(42, unboxed);

            unboxed = 100;
            Assert.Equal(100, (int)boxed);
        }
    }
}
