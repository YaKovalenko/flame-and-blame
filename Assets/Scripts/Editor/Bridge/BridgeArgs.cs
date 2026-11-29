using System.Globalization;
using System.Text;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public readonly struct BridgeArgs
    {
        public readonly string Raw;
        public readonly string[] Parts;
        public readonly StringBuilder Log;

        public BridgeArgs(string raw, StringBuilder log)
        {
            Raw = raw;
            Parts = raw.Split(' ');
            Log = log;
        }

        public string this[int i] => Parts[i];
        public bool Is(int i, string value) => Parts.Length > i && Parts[i] == value;
        public float F(int i) => float.Parse(Parts[i], CultureInfo.InvariantCulture);
        public int I(int i) => int.Parse(Parts[i]);
        public Vector3 V(int i) => new Vector3(F(i), F(i + 1), F(i + 2));
        public GameObject Go(int i = 0) => GameObject.Find(Parts[i]) ?? throw new System.Exception("not found " + Parts[i]);
        public T Get<T>(int i = 0) where T : Component => Go(i).GetComponent<T>();
        public void Line(string s) => Log.AppendLine(s);
    }
}
