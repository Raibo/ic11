namespace ic11.Tests;

[TestClass]
public sealed class FunctionArgumentTests
{
    [TestMethod]
    [DataRow(-3.0, 1)]
    [DataRow(0.0, 128)]
    [DataRow(1.0, 1)]
    [DataRow(1.0, 128)]
    [DataRow(7.0, 128)]
    public void StatementArgumentsPreserveTheirSharedInput(double input, int cyclesPerTick)
    {
        AssertResult("""
            void Show(b, c) { Base.Setting = b + c; }
            void Main() {
                var a = Base.Setting;
                Show(a + 1, a + 2);
            }
            """, input, 2 * input + 3, cyclesPerTick);
    }

    [TestMethod]
    [DataRow("a + 1, a + 2, a + 3", 234.0)]
    [DataRow("a, a + 1, a + 2", 123.0)]
    [DataRow("(a + 1) * (a + 2), a + 4, a - 1", 650.0)]
    [DataRow("a + 1, (a + 2) * (a + 3), a", 321.0)]
    [DataRow("a + 1, Identity(a + 2), a", 231.0)]
    [DataRow("Identity(a + 1), a + 2, Identity(a + 3)", 234.0)]
    public void CompoundArgumentsKeepTheirValuesAndParameterPositions(string arguments, double expected)
    {
        var source = $$"""
            real Identity(x) { return x; }
            void Show(first, second, third) { Base.Setting = first * 100 + second * 10 + third; }
            void Main() {
                var a = Base.Setting;
                Show({{arguments}});
            }
            """;
        foreach (var cyclesPerTick in new[] { 1, 128 })
            AssertResult(source, 1, expected, cyclesPerTick);
    }

    [TestMethod]
    [DataRow("Base.Setting = Add(a + 1, a + 2);", 5.0)]
    [DataRow("Base.Setting = Add(a + 1, Add(a + 2, a + 3));", 9.0)]
    [DataRow("Base.Setting = Add(Add(a + 1, a + 2), a + 3);", 9.0)]
    [DataRow("a = Add(a + 1, a + 2); Base.Setting = a;", 5.0)]
    public void CallsUsedAsExpressionsPreserveSharedInputs(string statement, double expected)
    {
        var source = $$"""
            real Add(b, c) { return b + c; }
            void Main() {
                var a = Base.Setting;
                {{statement}}
            }
            """;
        foreach (var cyclesPerTick in new[] { 1, 128 })
            AssertResult(source, 1, expected, cyclesPerTick);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(128)]
    public void NestedCallsKeepTheExistingRightToLeftArgumentEvaluationOrder(int cyclesPerTick)
    {
        AssertResult("""
            real Next() { Base.Mode = Base.Mode + 1; return Base.Mode; }
            real Encode(first, second) { return first * 10 + second; }
            void Main() { Base.Setting = Encode(Next(), Next()); }
            """, 0, 21, cyclesPerTick);
    }

    private static void AssertResult(string source, double input, double expected, int cyclesPerTick)
    {
        var assembly = Program.CompileText(source);
        var emulator = new Emulator.Emulator(cyclesPerTick);
        emulator.LoadProgram(assembly.Split('\n'));
        emulator.Devices[6]!.SetProperty("Setting", input);
        emulator.Devices[6]!.SetProperty("Mode", 0);
        for (var tick = 0; tick < 1000 && !emulator.Stopped; tick++)
            emulator.Run();
        Assert.IsTrue(emulator.Stopped, $"Program did not terminate.\n{assembly}");
        Assert.AreEqual(expected, emulator.Devices[6]!.GetProperty("Setting"), 1e-10, assembly);
        Assert.AreEqual(0.0, emulator.Registers[emulator.StackPointerRegister], assembly);
    }
}
