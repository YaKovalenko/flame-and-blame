using System.Text;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class SelfTestReport
    {
        readonly StringBuilder _lines = new StringBuilder();

        public int Passed { get; private set; }
        public int Failed { get; private set; }

        public void Check(string name, bool ok, string detail)
        {
            if (ok) Passed++; else Failed++;
            string line = $"{(ok ? "PASS" : "FAIL")}  {name}  ({detail})";
            _lines.AppendLine(line);
            Debug.Log("[ThermalTest] " + line);
        }

        public override string ToString() => $"THERMAL SELF-TEST: {Passed} passed, {Failed} failed   (F8 to rerun)\n" + _lines;
    }
}
