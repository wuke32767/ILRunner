using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.Utils;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class MakeGetterIlTest
    {
        [Fact]
        public void Ldfld_OnStructLocal_Interpreted()
        {
            using var dmd = new DynamicMethodDefinition("SF", typeof(int), []);

            using var ilContext = new ILContext(dmd.Definition);
            var ic = new ILCursor(ilContext);

            var tp = dmd.Definition.Module.ImportReference(typeof(SamplePoint));
            var fX = dmd.Definition.Module.ImportReference(typeof(SamplePoint).GetField("X")!);
            var fY = dmd.Definition.Module.ImportReference(typeof(SamplePoint).GetField("Y")!);

            var loc = new VariableDefinition(tp);
            ilContext.Method.Body.Variables.Add(loc);

            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Initobj, tp);
            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Ldc_I4, 99);
            ic.Emit(OpCodes.Stfld, fX);
            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Ldc_I4, 77);
            ic.Emit(OpCodes.Stfld, fY);
            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Ldfld, fX);
            ic.Emit(OpCodes.Ldloca, loc);
            ic.Emit(OpCodes.Ldfld, fY);
            ic.Emit(OpCodes.Add);
            ic.Emit(OpCodes.Ret);

            var func = dmd.Generate().CreateDelegate<Func<int>>();
            Assert.Equal(176, func());

            var runner = new RunnerFactory(dmd.Definition);
            var result = (int)runner.FakeEntry.Invoke(null, [])!;
            Assert.Equal(176, result);
        }
    }
}
