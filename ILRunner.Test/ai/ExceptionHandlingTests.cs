using MonoMod.Utils;
using System.Numerics;
using System.Reflection;
using Xunit;

namespace WritingMango.ILRunner.Test
{
    public class ExceptionHandlingTests
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(ExceptionHandlingTests).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }

        [Fact]
        public void TryCatchSimpleTest()
        {
            TestHelper(nameof(TryCatchSimple));
        }
        [Fact]
        public void TryCatchSimple()
        {
            try { throw new InvalidOperationException("test_msg"); }
            catch (InvalidOperationException ex) { Assert.Equal("test_msg", ex.Message); }
        }

        [Fact]
        public void TryCatchMultipleTypesTest()
        {
            TestHelper(nameof(TryCatchMultipleTypes));
        }
        [Fact]
        public void TryCatchMultipleTypes()
        {
            int which = 0;
            try { throw new ArgumentNullException("x"); }
            catch (ArgumentNullException) { which = 1; }
            catch (ArgumentException) { which = 2; }
            catch (Exception) { which = 3; }
            Assert.Equal(1, which);

            try { throw new ArgumentException("y"); }
            catch (ArgumentNullException) { which = 4; }
            catch (ArgumentException) { which = 5; }
            catch (Exception) { which = 6; }
            Assert.Equal(5, which);

            try { throw new Exception("z"); }
            catch (ArgumentNullException) { which = 7; }
            catch (ArgumentException) { which = 8; }
            catch (Exception) { which = 9; }
            Assert.Equal(9, which);
        }

        [Fact]
        public void TryFinallyNoExceptionTest()
        {
            TestHelper(nameof(TryFinallyNoException));
        }
        [Fact]
        public void TryFinallyNoException()
        {
            int x = 0;
            try { x = 1; }
            finally { x = 2; }
            Assert.Equal(2, x);
        }

        [Fact]
        public void TryFinallyWithExceptionTest()
        {
            TestHelper(nameof(TryFinallyWithException));
        }
        [Fact]
        public void TryFinallyWithException()
        {
            int x = 0;
            try
            {
                try { throw new InvalidOperationException("inner"); }
                finally { x = 1; }
            }
            catch (InvalidOperationException ex)
            {
                Assert.Equal("inner", ex.Message);
                Assert.Equal(1, x);
            }
        }

        [Fact]
        public void TryCatchFinallyTest()
        {
            TestHelper(nameof(TryCatchFinally));
        }
        [Fact]
        public void TryCatchFinally()
        {
            int phase = 0;
#pragma warning disable CS0162
            try { throw new InvalidOperationException("a"); phase = 99; }
#pragma warning restore CS0162
            catch (InvalidOperationException)
            {
                phase = 1;
            }
            finally { phase++; }
            Assert.Equal(2, phase);
        }

        [Fact]
        public void ExceptionFilterMatchTest()
        {
            TestHelper(nameof(ExceptionFilterMatch));
        }
        [Fact]
        public void ExceptionFilterMatch()
        {
            int code = 0;
            try { throw new ArgumentException("test"); }
            catch (ArgumentException ex) when (ex.Message == "test") { code = 1; }
            catch (ArgumentException) { code = 2; }
            Assert.Equal(1, code);
        }

        [Fact]
        public void ExceptionFilterFailTest()
        {
            TestHelper(nameof(ExceptionFilterFail));
        }
        [Fact]
        public void ExceptionFilterFail()
        {
            int code = 0;
            try { throw new ArgumentException("other"); }
            catch (ArgumentException ex) when (ex.Message == "test") { code = 1; }
            catch (ArgumentException) { code = 2; }
            Assert.Equal(2, code);
        }

        [Fact]
        public void ExceptionFilterWithSideEffectTest()
        {
            TestHelper(nameof(ExceptionFilterWithSideEffect));
        }
        [Fact]
        public void ExceptionFilterWithSideEffect()
        {
            int count = 0;
            try { throw new Exception("a"); }
            catch (Exception) when (count++ == 0) { }
            Assert.Equal(1, count);
        }

        [Fact]
        public void NestedTryCatchInnerTest()
        {
            TestHelper(nameof(NestedTryCatchInner));
        }
        [Fact]
        public void NestedTryCatchInner()
        {
            int track = 0;
            try
            {
#pragma warning disable CS0162
                try { throw new InvalidOperationException(); track = 9; }
#pragma warning restore CS0162
                catch (InvalidOperationException) { track = 1; }
                track = 2;
            }
            catch { track = 3; }
            Assert.Equal(2, track);
        }

        [Fact]
        public void NestedTryCatchPropagationTest()
        {
            TestHelper(nameof(NestedTryCatchPropagation));
        }
        [Fact]
        public void NestedTryCatchPropagation()
        {
            int track = 0;
            try
            {
#pragma warning disable CS0162
                try { throw new InvalidOperationException(); track = 9; }
#pragma warning restore CS0162
                catch (ArgumentException) { track = 1; }
                track = 2;
            }
            catch (InvalidOperationException) { track = 3; }
            Assert.Equal(3, track);
        }

        [Fact]
        public void ExceptionInCatchTest()
        {
            TestHelper(nameof(ExceptionInCatch));
        }
        [Fact]
        public void ExceptionInCatch()
        {
            int phase = 0;
            try
            {
                try { throw new ArgumentException("first"); }
                catch (ArgumentException)
                {
                    phase = 1;
                    throw new InvalidOperationException("second");
                }
            }
            catch (InvalidOperationException ex)
            {
                Assert.Equal("second", ex.Message);
                Assert.Equal(1, phase);
            }
        }

        [Fact]
        public void ExceptionInFinallyTest()
        {
            TestHelper(nameof(ExceptionInFinally));
        }
        [Fact]
        public void ExceptionInFinally()
        {
            int phase = 0;
            try
            {
                try { throw new ArgumentException("first"); }
                finally
                {
                    phase = 1;
                    throw new InvalidOperationException("second");
                }
            }
            catch (InvalidOperationException ex)
            {
                Assert.Equal("second", ex.Message);
                Assert.Equal(1, phase);
            }
        }

        [Fact]
        public void DeepNestedTryCatchFinallyTest()
        {
            TestHelper(nameof(DeepNestedTryCatchFinally));
        }
        [Fact]
        public void DeepNestedTryCatchFinally()
        {
            int[] log = new int[8];
            int idx = 0;
            try
            {
                log[idx++] = 1;
                try
                {
                    log[idx++] = 2;
                    try
                    {
                        log[idx++] = 3;
                        throw new InvalidOperationException("deep");
                    }
                    catch (InvalidOperationException) { log[idx++] = 4; }
                    finally { log[idx++] = 5; }
                    log[idx++] = 6;
                }
                finally { log[idx++] = 7; }
            }
            finally { log[idx++] = 8; }
            Assert.Equal(8, idx);
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, log);
        }

        [Fact]
        public void FilterWithNestedTryCatchTest()
        {
            TestHelper(nameof(FilterWithNestedTryCatch));
        }
        [Fact]
        public void FilterWithNestedTryCatch()
        {
            int phase = 0;
            try
            {
                throw new ArgumentException("trigger");
            }
            catch (ArgumentException ex) when (ex.Message == "trigger")
            {
                try { throw new InvalidOperationException("nested"); }
                catch (InvalidOperationException) { phase = 1; }
            }
            Assert.Equal(1, phase);
        }

        [Fact]
        public void ReturnInsideTryFinallyTest()
        {
            TestHelper(nameof(ReturnInsideTryFinally));
        }
        [Fact]
        public void ReturnInsideTryFinally()
        {
            var _exceptionTrace = -1;
            try
            {
                try { _exceptionTrace = 1; return; }
                finally { _exceptionTrace = 2; }
            }
            finally
            {
                Assert.Equal(2, _exceptionTrace);
            }
        }

        [Fact]
        public void ComplexMultiLevelExceptionTest()
        {
            TestHelper(nameof(ComplexMultiLevelException));
        }
        [Fact]
        public void ComplexMultiLevelException()
        {
            var _exceptionTrace = 0;
            try
            {
                _exceptionTrace |= 1;
                try
                {
                    _exceptionTrace |= 2;
                    try
                    {
                        _exceptionTrace |= 4;
                        throw new InvalidOperationException("boom");
                    }
                    catch (ArgumentException) { _exceptionTrace |= 8; }
                    finally { _exceptionTrace |= 16; }
                    _exceptionTrace |= 32;
                }
                catch (InvalidOperationException) { _exceptionTrace |= 64; }
                finally { _exceptionTrace |= 128; }
                _exceptionTrace |= 256;
            }
            catch { _exceptionTrace |= 512; }
            finally { _exceptionTrace |= 1024; }
            int expected = 1 | 2 | 4 | 16 | 64 | 128 | 256 | 1024;
            Assert.Equal(expected, _exceptionTrace);
        }

        [Fact]
        public void RethrowCaughtOuterTest()
        {
            TestHelper(nameof(RethrowCaughtOuter));
        }
        [Fact]
        public void RethrowCaughtOuter()
        {
            int phase = 0;
            try
            {
                try { throw new InvalidOperationException("inner"); }
                catch { phase = 1; throw; }
            }
            catch (InvalidOperationException ex)
            {
                Assert.Equal("inner", ex.Message);
            // Per ECMA spec, exception in filter is swallowed and filter returns false.
            // The original exception (ArgumentException) should continue to the next catch handler.
            Assert.Equal(1, phase);
                phase = 2;
            }
            Assert.Equal(2, phase);
        }

        static bool ThrowInFilter() => throw new InvalidOperationException("filter exception");

        [Fact]
        public void ExceptionInFilterFallsThroughTest()
        {
            TestHelper(nameof(ExceptionInFilterFallsThrough));
        }
        [Fact]
        public void ExceptionInFilterFallsThrough()
        {
            int phase = 0;
            try
            {
#pragma warning disable CS0162
                try { throw new ArgumentException("first"); phase = 9; }
#pragma warning restore CS0162
                catch (ArgumentException) when (ThrowInFilter()) { phase = 9; }
                catch (ArgumentException) { phase = 1; }
            }
            catch (InvalidOperationException) { phase = 2; }
            catch { phase = 9; }
            Assert.Equal(1, phase);
        }
    }
}
