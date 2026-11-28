using System;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class TrailerShot
    {
        public float dur;
        public Vector3 pos, look;
        public bool cut, thermal;
        public ThermalCameraController.TicMode mode = ThermalCameraController.TicMode.Fire;
        public string chapter, title, body;
        public bool black, punch, full, wipe;
        public Transform follow;
        public float fov = 55f;
        public Action start;
        public Func<float, ThermalCameraController.TicMode?> palette;
        public int range;
        public Vector2 manual;
        public Action<float> tick;
    }

    public readonly struct TrailerView
    {
        public readonly TrailerShot Shot;
        public readonly float T;
        public readonly bool Last, HideCaptions;
        public readonly string Chapter;

        public TrailerView(TrailerShot shot, float t, bool last, bool hideCaptions, string chapter)
        {
            Shot = shot;
            T = t;
            Last = last;
            HideCaptions = hideCaptions;
            Chapter = chapter;
        }
    }
}
