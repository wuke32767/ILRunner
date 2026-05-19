using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.Utils;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class UnboxGcTest
    {
        [Fact]
        public void Unbox_ThenGcCollect_ThenLdobj_ShouldPreserveValue()
        {
            using var dmd = new DynamicMethodDefinition(
                "UnboxGcTest",
                typeof(SamplePoint),
                [typeof(object)]);

            using var ilContext = new ILContext(dmd.Definition);
            var ic = new ILCursor(ilContext);

            var tSamplePoint = dmd.Definition.Module.ImportReference(typeof(SamplePoint));
            var mGcCollect = dmd.Definition.Module.ImportReference(
                typeof(GC).GetMethod("Collect",
                    [typeof(int), typeof(GCCollectionMode), typeof(bool), typeof(bool)])!);

            ic.Emit(OpCodes.Ldarg_0);
            ic.Emit(OpCodes.Unbox, tSamplePoint);
            ic.Emit(OpCodes.Ldc_I4_2);
            ic.Emit(OpCodes.Ldc_I4_1);
            ic.Emit(OpCodes.Ldc_I4_1);
            ic.Emit(OpCodes.Ldc_I4_1);
            ic.Emit(OpCodes.Call, mGcCollect);
            ic.Emit(OpCodes.Ldobj, tSamplePoint);
            ic.Emit(OpCodes.Ret);

            var runner = new RunnerFactory(dmd.Definition);

            var builtMethod = dmd.Generate();
            var func = builtMethod.CreateDelegate<Func<object, SamplePoint>>();

            object boxed = new SamplePoint(42, 99);
            var directResult = func(boxed);
            Assert.Equal(42, directResult.X);
            Assert.Equal(99, directResult.Y);

            var fakeResult = (SamplePoint)runner.FakeEntry.Invoke(null, [boxed])!;
            Assert.Equal(42, fakeResult.X);
            Assert.Equal(99, fakeResult.Y);
        }
    }
}
