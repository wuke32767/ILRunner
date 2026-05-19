using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.Utils;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class ValueTypeFieldAccessTest
    {
        delegate int GetXDelegate(ref SamplePoint pt);

        [Fact]
        public void Ldfld_OnValueType_ShouldWork()
        {
            using var dmd = new DynamicMethodDefinition(
                "LdfldValueType",
                typeof(int),
                [typeof(SamplePoint).MakeByRefType()]);

            using var ilContext = new ILContext(dmd.Definition);
            var ic = new ILCursor(ilContext);

            var fldX = dmd.Definition.Module.ImportReference(
                typeof(SamplePoint).GetField(nameof(SamplePoint.X))!);

            ic.Emit(OpCodes.Ldarg_0);
            ic.Emit(OpCodes.Ldfld, fldX);
            ic.Emit(OpCodes.Ret);

            var builtMethod = dmd.Generate();
            var func = builtMethod.CreateDelegate<GetXDelegate>();

            var pt = new SamplePoint(42, 99);
            Assert.Equal(42, func(ref pt));

            var runner = new RunnerFactory(dmd.Definition);
            var result = (int)runner.FakeEntry.Invoke(null, [pt])!;
            Assert.Equal(42, result);
        }

        [Fact]
        public void StructFieldAccess_FullMethod()
        {
            using var dmd = new DynamicMethodDefinition(
                "StructFieldAccess",
                typeof(int),
                []);

            using var ilContext = new ILContext(dmd.Definition);
            var ic = new ILCursor(ilContext);

            var mSamplePoint = dmd.Definition.Module.ImportReference(typeof(SamplePoint));
            var fldX = dmd.Definition.Module.ImportReference(
                typeof(SamplePoint).GetField(nameof(SamplePoint.X))!);
            var fldY = dmd.Definition.Module.ImportReference(
                typeof(SamplePoint).GetField(nameof(SamplePoint.Y))!);

            var loc = new VariableDefinition(mSamplePoint);
            ilContext.Method.Body.Variables.Add(loc);

            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Initobj, mSamplePoint);
            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Ldc_I4, 7);
            ic.Emit(OpCodes.Stfld, fldX);
            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Ldc_I4, 14);
            ic.Emit(OpCodes.Stfld, fldY);

            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Ldfld, fldX);
            ic.Emit(OpCodes.Ret);

            var builtMethod = dmd.Generate();
            var func = builtMethod.CreateDelegate<Func<int>>();
            Assert.Equal(7, func());

            var runner = new RunnerFactory(dmd.Definition);
            var result = (int)runner.FakeEntry.Invoke(null, [])!;
            Assert.Equal(7, result);
        }
    }
}
