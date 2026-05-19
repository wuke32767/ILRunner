using MonoMod.Cil;
using MonoMod;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class Class1
    {
        void TestHelper(string torun)
        {
            //Switches.SetSwitchValue(Switches.DMDType, "cecil");
            using DynamicMethodDefinition dmd = new(typeof(Class1).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }
        [Fact]
        public void HelloTest()
        {
            TestHelper(nameof(Hello));
        }
        [Fact]
        public void Hello()
        {
            Console.WriteLine("Hello World!");
            Assert.True(true);
            Debug.Write("Hello World!");
        }
        [Fact]
        public void CalliTest()
        {
            TestHelper(nameof(Hello));
        }
        [Fact]
        public unsafe void Calli()
        {
            var i = 0;
            Upgraded u = Upgrade;
            u(ref i);
            Assert.Equal(1, i);
            var fx = u.Method.MethodHandle.GetFunctionPointer();
            var fp = (delegate*<ref int, void>)fx;
            fp(ref i);
            Assert.Equal(2, i);
        }
        delegate void Upgraded(ref int i);
        static void Upgrade(ref int i)
        {
            i++;
        }
        [Fact]
        public void BrokenDreamTest()
        {
            TestHelper(nameof(BrokenDream));
        }
        [Fact]
        public unsafe void BrokenDream()
        {
            for (int i1 = 0; i1 < 1000000; i1++)
            {
                var i = 0;
                BrokenHelper(ref i);
                Assert.Equal(1, i);
            }
        }
        static ref int BrokenHelper(ref int i)
        {
            i++;
            return ref i;
        }

    }

}

