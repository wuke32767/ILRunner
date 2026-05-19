using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Xunit;
using static WritingMango.ILRunner.Test.GeneralTest.Helpers;

namespace WritingMango.ILRunner.Test
{
    public class GeneralTest
    {
        void TestHelper(string torun)
        {
            using DynamicMethodDefinition dmd = new(typeof(GeneralTest).GetMethod(torun)!);
            var r = new RunnerFactory(dmd.Definition);
            r.FakeEntry.Invoke(null, [this]);
        }
        [Fact]
        public void AdditionTest()
        {
            TestHelper(nameof(Addition));
        }
        [Fact]
        public void Addition()
        {
            int a = 5;
            int b = 7;
            int sum = a + b;

            Assert.Equal(12, sum);
        }
        [Fact]
        public void RefTest()
        {
            TestHelper(nameof(Ref));
        }
        [Fact]
        public unsafe void Ref()
        {
            int[] arr = [1, 2, 2, 5];
            ref var brr = ref arr[2];
            var p = Unsafe.AsPointer(ref brr);
            GC.Collect(2, GCCollectionMode.Forced, true, true);
            var q = Unsafe.AsPointer(ref brr);
            Assert.Equal(2, brr);
            Assert.False(p == q);
        }
        [Fact]
        public void GradeManagementTest()
        {
            TestHelper(nameof(GradeManagement));
        }

        [Fact]
        public void GradeManagement()
        {
            var students = new List<(string Name, int Score)>
            {
                ("Alice", 85),
                ("Bob", 92),
                ("Charlie", 78),
                ("David", 60),
                ("Eva", 45),
                ("Frank", 100)
            };

            double averageScore = students.Average(s => s.Score);
            Assert.Equal(76.67, Math.Round(averageScore, 2));

            var passed = students.Where(s => s.Score >= 60).ToList();
            Assert.Equal(5, passed.Count);

            int maxScore = students.Max(s => s.Score);
            int minScore = students.Min(s => s.Score);
            Assert.Equal(100, maxScore);
            Assert.Equal(45, minScore);

            var graded = students.Select(s => new
            {
                s.Name,
                s.Score,
                Grade = s.Score switch
                {
                    >= 90 => "A",
                    >= 80 => "B",
                    >= 70 => "C",
                    >= 60 => "D",
                    _ => "F"
                }
            }).ToList();

            Assert.Equal("B", graded.First(g => g.Name == "Alice").Grade);
            Assert.Equal("A", graded.First(g => g.Name == "Bob").Grade);
            Assert.Equal("F", graded.First(g => g.Name == "Eva").Grade);

            var ex = Assert.Throws<ArgumentException>(() => Helpers.ValidateStudentAge(-5));
            Assert.Equal("non neg", ex.Message);

            string nameList = string.Join(", ", students.Select(s => s.Name).OrderBy(n => n));
            Assert.Equal("Alice, Bob, Charlie, David, Eva, Frank", nameList);

            var highScores = students.Where(s => s.Score >= 80).Select(s => s.Name).ToHashSet();
            var lowScores = students.Where(s => s.Score < 70).Select(s => s.Name).ToHashSet();
            Assert.Contains("Bob", highScores);
            Assert.Contains("Eva", lowScores);
            Assert.DoesNotContain("Charlie", lowScores);

            Assert.Empty(highScores.Intersect(lowScores));
        }

        [Fact]
        public void BranchingLogicTest()
        {
            using ILHook hook = new(((Delegate)EvaluateStatus).Method, il =>
            {
                ILCursor ic = new(il);
                var x = new RunnerFactory(il.Method,
                    // not singleton not safe
                    typeof(Class1).GetField(nameof(Anything))
                    );
                il.Body.Instructions.Clear();
                ic.EmitLdarg0();
                ic.EmitLdarg1();
                ic.EmitLdarg2();
                ic.EmitCall(x.FakeEntry);
                ic.EmitRet();
            });
            BranchingLogic();
        }
        public static object? Anything;

        [Fact]
        public void BranchingLogic()
        {
            Assert.Equal("Black", EvaluateStatus(-10, "start"));
            Assert.Equal("Red", EvaluateStatus(5, "active"));
            Assert.Equal("Brown", EvaluateStatus(15, "pending"));
            Assert.Equal("Green", EvaluateStatus(25, "done"));
            Assert.Equal("Blue", EvaluateStatus(42, "unknown"));
            Assert.Equal("Gray", EvaluateStatus(100, "retry"));
            Assert.Equal("Invalid input", EvaluateStatus(8, ""));
            Assert.Equal("Negative score", EvaluateStatus(-1, "pending"));
            Assert.Equal("Fallback", EvaluateStatus(0, "extreme"));
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public string EvaluateStatus(int score, string? phase)
        {
            if (score < 0)
            {
                if (phase == "start" || phase == "active")
                    return "Black";
                return "Negative score";
            }

            if (string.IsNullOrWhiteSpace(phase))
                return "Invalid input";

            switch (phase.ToLower())
            {
                case "start":
                    return score > 20 ? "White" : "Black";
                case "active":
                    if (score < 10)
                        return "Red";
                    else if (score >= 10 && score < 20)
                        return "Orange";
                    else
                        return "Purple";
                case "pending":
                    return score % 2 == 0 ? "Yellow" : "Brown";
                case "done":
                case "complete":
                    return score >= 25 ? "Green" : "Cyan";
                case "retry":
                    for (int i = 0; i < score; i++)
                    {
                        if (i == 50)
                            return "Gray";
                    }
                    return "Silver";
                default:
                    return score == 42 ? "Blue" : "Fallback";
            }
        }
        [Fact]
        public unsafe void ComplexTypesAndPointersTest()
        {
            TestHelper(nameof(ComplexTypesAndPointers));
        }

        [Fact]
        public unsafe void ComplexTypesAndPointers()
        {
            var dict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            dict["one"] = 1;
            dict["TWO"] = 2;
            dict["Three"] = 3;
            Assert.True(dict.ContainsKey("One"));
            Assert.Equal(2, dict["two"]);

            int value = 10;
            RefModifier(ref value);
            Assert.Equal(20, value);

            var pair = new Pair<int, string>(42, "answer");
            Assert.Equal(42, pair.First);
            Assert.Equal("answer", pair.Second);

            int[] numbers = { 5, 15, 25 };
            ref int third = ref Find(numbers, 25);
            third = 99;
            Assert.Equal(99, numbers[2]);

            int* ptr = stackalloc int[3] { 100, 200, 300 };
            Assert.Equal(100, *ptr);
            Assert.Equal(200, *(ptr + 1));
            Assert.Equal(300, ptr[2]);

            var point = new Point(10, 20);
            Point* pPoint = &point;
            pPoint->X = 30;
            Assert.Equal(30, pPoint->X);
            Assert.Equal(20, pPoint->Y);

            Span<int> span = stackalloc int[] { 1, 2, 3 };
            ref int firstRef = ref span[0];
            firstRef = 9;
            Assert.Equal(9, span[0]);

            Func<int, int, string> combine = (a, b) => $"{a}+{b}";
            Assert.Equal("7+8", combine(7, 8));
        }
        [Fact]
        public void LargeSwitchIntTest()
        {
            using ILHook hook = new(((Delegate)EvaluateNumber).Method, il =>
            {
                ILCursor ic = new(il);
                var x = new RunnerFactory(il.Method);
                il.Body.Instructions.Clear();
                ic.EmitLdarg0();
                ic.EmitLdarg1();
                ic.EmitCall(x.FakeEntry);
                ic.EmitRet();
            });
            LargeSwitchInt();
        }
        [Fact]
        public void LargeSwitchInt()
        {
            Assert.Equal("Zero", EvaluateNumber(0));
            Assert.Equal("One", EvaluateNumber(1));
            Assert.Equal("Two", EvaluateNumber(2));
            Assert.Equal("Three", EvaluateNumber(3));
            Assert.Equal("Four", EvaluateNumber(4));
            Assert.Equal("Five", EvaluateNumber(5));
            Assert.Equal("Six", EvaluateNumber(6));
            Assert.Equal("Seven", EvaluateNumber(7));
            Assert.Equal("Eight", EvaluateNumber(8));
            Assert.Equal("Nine", EvaluateNumber(9));
            Assert.Equal("Ten", EvaluateNumber(10));
            Assert.Equal("Eleven", EvaluateNumber(11));
            Assert.Equal("Twelve", EvaluateNumber(12));
            Assert.Equal("Thirteen", EvaluateNumber(13));
            Assert.Equal("Fourteen", EvaluateNumber(14));
            Assert.Equal("Fifteen", EvaluateNumber(15));
            Assert.Equal("Sixteen", EvaluateNumber(16));
            Assert.Equal("Seventeen", EvaluateNumber(17));
            Assert.Equal("Eighteen", EvaluateNumber(18));
            Assert.Equal("Nineteen", EvaluateNumber(19));
            Assert.Equal("Twenty", EvaluateNumber(20));
            Assert.Equal("Twenty One", EvaluateNumber(21));
            Assert.Equal("Twenty Two", EvaluateNumber(22));
            Assert.Equal("Twenty Three", EvaluateNumber(23));
            Assert.Equal("Twenty Four", EvaluateNumber(24));
            Assert.Equal("Twenty Five", EvaluateNumber(25));
            Assert.Equal("Twenty Six", EvaluateNumber(26));
            Assert.Equal("Twenty Seven", EvaluateNumber(27));
            Assert.Equal("Twenty Eight", EvaluateNumber(28));
            Assert.Equal("Twenty Nine", EvaluateNumber(29));
            Assert.Equal("Thirty", EvaluateNumber(30));
            Assert.Equal("Thirty One", EvaluateNumber(31));
            Assert.Equal("Thirty Two", EvaluateNumber(32));
            Assert.Equal("Thirty Three", EvaluateNumber(33));
            Assert.Equal("Thirty Four", EvaluateNumber(34));
            Assert.Equal("Thirty Five", EvaluateNumber(35));
            Assert.Equal("Thirty Six", EvaluateNumber(36));
            Assert.Equal("Thirty Seven", EvaluateNumber(37));
            Assert.Equal("Thirty Eight", EvaluateNumber(38));
            Assert.Equal("Thirty Nine", EvaluateNumber(39));
            Assert.Equal("Forty", EvaluateNumber(40));
            Assert.Equal("Forty One", EvaluateNumber(41));
            Assert.Equal("Forty Two", EvaluateNumber(42));
            Assert.Equal("Forty Three", EvaluateNumber(43));
            Assert.Equal("Forty Four", EvaluateNumber(44));
            Assert.Equal("Forty Five", EvaluateNumber(45));
            Assert.Equal("Forty Six", EvaluateNumber(46));
            Assert.Equal("Forty Seven", EvaluateNumber(47));
            Assert.Equal("Forty Eight", EvaluateNumber(48));
            Assert.Equal("Forty Nine", EvaluateNumber(49));
            Assert.Equal("Fifty", EvaluateNumber(50));
            Assert.Equal("Out of range", EvaluateNumber(51));
            Assert.Equal("Out of range", EvaluateNumber(-1));
            Assert.Equal("Out of range", EvaluateNumber(100));
        }

        private string EvaluateNumber(int number)
        {
            switch (number)
            {
                case 0: return "Zero";
                case 1: return "One";
                case 2: return "Two";
                case 3: return "Three";
                case 4: return "Four";
                case 5: return "Five";
                case 6: return "Six";
                case 7: return "Seven";
                case 8: return "Eight";
                case 9: return "Nine";
                case 10: return "Ten";
                case 11: return "Eleven";
                case 12: return "Twelve";
                case 13: return "Thirteen";
                case 14: return "Fourteen";
                case 15: return "Fifteen";
                case 16: return "Sixteen";
                case 17: return "Seventeen";
                case 18: return "Eighteen";
                case 19: return "Nineteen";
                case 20: return "Twenty";
                case 21: return "Twenty One";
                case 22: return "Twenty Two";
                case 23: return "Twenty Three";
                case 24: return "Twenty Four";
                case 25: return "Twenty Five";
                case 26: return "Twenty Six";
                case 27: return "Twenty Seven";
                case 28: return "Twenty Eight";
                case 29: return "Twenty Nine";
                case 30: return "Thirty";
                case 31: return "Thirty One";
                case 32: return "Thirty Two";
                case 33: return "Thirty Three";
                case 34: return "Thirty Four";
                case 35: return "Thirty Five";
                case 36: return "Thirty Six";
                case 37: return "Thirty Seven";
                case 38: return "Thirty Eight";
                case 39: return "Thirty Nine";
                case 40: return "Forty";
                case 41: return "Forty One";
                case 42: return "Forty Two";
                case 43: return "Forty Three";
                case 44: return "Forty Four";
                case 45: return "Forty Five";
                case 46: return "Forty Six";
                case 47: return "Forty Seven";
                case 48: return "Forty Eight";
                case 49: return "Forty Nine";
                case 50: return "Fifty";
                default: return "Out of range";
            }
        }
        internal static class Helpers
        {
            public struct Point
            {
                public int X;
                public int Y;

                public Point(int x, int y)
                {
                    X = x;
                    Y = y;
                }
            }

            public class Pair<TFirst, TSecond>
            {
                public TFirst First { get; }
                public TSecond Second { get; }

                public Pair(TFirst first, TSecond second)
                {
                    First = first;
                    Second = second;
                }
            }

            public static ref int Find(int[] array, int target)
            {
                for (int i = 0; i < array.Length; i++)
                {
                    if (array[i] == target)
                        return ref array[i];
                }
                throw new InvalidOperationException("Not found");
            }

            public static void RefModifier(ref int x)
            {
                x *= 2;
            }

            public static void ValidateStudentAge(int age)
            {
                if (age < 0)
                    throw new ArgumentException("non neg");
            }
        }

        [Fact]
        public void ConstrainedCallvirtOnValueTypeTest()
        {
            TestHelper(nameof(ConstrainedCallvirtOnValueType));
        }
        [Fact]
        public void ConstrainedCallvirtOnValueType()
        {
            IComparable<int> pt = new ConstrainedValue(42);
            Assert.Equal(0, pt.CompareTo(42));
            Assert.Equal(-1, pt.CompareTo(100));
            Assert.Equal(1, pt.CompareTo(0));
        }

        [Fact]
        public void VirtualCallOnBoxedValueTypeTest()
        {
            TestHelper(nameof(VirtualCallOnBoxedValueType));
        }
        [Fact]
        public void VirtualCallOnBoxedValueType()
        {
            object boxed = 42;
            Assert.True(boxed.Equals(42));

            object boxedStr = "hello";
            Assert.True(boxedStr.Equals("hello"));
            Assert.False(boxedStr.Equals("world"));
        }

        public struct ConstrainedValue(int val) : IComparable<int>
        {
            public int Value = val;
            public int CompareTo(int other) => Value.CompareTo(other);
        }

    }
}
