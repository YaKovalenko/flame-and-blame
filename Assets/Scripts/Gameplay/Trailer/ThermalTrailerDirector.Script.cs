using System;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public partial class ThermalTrailerDirector
    {
        const ThermalCameraController.TicMode Fire = ThermalCameraController.TicMode.Fire, Black = ThermalCameraController.TicMode.BlackHot,
            Iron = ThermalCameraController.TicMode.Ironbow;

        static readonly Vector3 ColdSpot = new Vector3(-12.8f, 1.7f, -0.6f);
        static readonly Vector3 WallSpot = new Vector3(10f, 1.6f, 0.4f);
        static readonly Vector3 RangeSpot = new Vector3(18.3f, 1.65f, -0.6f);

        static readonly float[] VoiceCues =
        {
            1.48f, 9f, 12.5f,
            18.4f, 22.5f, 31f, 40f,
            50.65f, 55f, 61f, 66f, 71f, 77f,
            82.3f, 88f,
            95f, 98.5f, 102f, 109f, 111.5f,
            116.4f, 123f, 130f,
            136f, 146f, 148f, 151f, 155f, 159f, 162f,
            167.5f,
        };

        static Vector3 P(Transform t, float up = 0f) => t ? t.position + Vector3.up * up : Vector3.zero;
        static Transform Find(string n) { var g = GameObject.Find(n); return g ? g.transform : null; }
        void Add(TrailerShot s) => _shots.Add(s);

        static Vector3 BoundsCenter(Transform t)
        {
            if (!t) return Vector3.zero;
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return t.position;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }

        void Build()
        {
            foreach (Action chapter in new Action[] { ColdOpen, WhatItSees, SmokeIntro, Suspects, Mirrors, HotWall, CoolDown, Range, Snitch, SnitchCaught, BehindMe, Outro })
                chapter();
        }

        void FitToVoice()
        {
            int n = Mathf.Min(VoiceCues.Length - 1, _shots.Count);
            for (int i = 0; i < n; i++)
                _shots[i].dur = Mathf.Max(0.8f, Voice(i + 1) - (i == 0 ? 0f : Voice(i)));
        }

        static float Voice(int i) => VoiceCues[i] / 1.1f - 1.045f;

        void ColdOpen()
        {
            Add(new TrailerShot { dur = 4.5f, cut = true, pos = ColdSpot, look = P(civilian, 0.9f), fov = 32f,
                title = "COLD OPEN", body = "Десь у цьому диму дихає людина. Бачите її? Я теж ні." });
            Add(new TrailerShot { dur = 4.5f, thermal = true, full = true, wipe = true, pos = ColdSpot + new Vector3(0.2f, 0f, 0.2f), look = P(civilian, 0.9f), fov = 30f,
                title = "REVEAL", body = "А тепловізор — бачить." });
            Add(new TrailerShot { dur = 4f, black = true, punch = true, cut = true, pos = ColdSpot, look = P(civilian, 0.9f),
                title = "FLAME & BLAME", body = "ДЕМО МЕХАНІКИ ТЕПЛОВІЗОРА" });
        }

        void WhatItSees()
        {
            Add(new TrailerShot { dur = 3.5f, cut = true, pos = new Vector3(-22.2f, 1.6f, 0.6f), look = new Vector3(-22.2f, 0.4f, 5f),
                chapter = "1 · ЩО БАЧИТЬ ТЕПЛОВІЗОР", title = "Boxes", body = "Червона коробка. Синя коробка." });
            Add(new TrailerShot { dur = 5f, thermal = true, mode = Fire, pos = new Vector3(-22.2f, 1.55f, 0.9f), look = new Vector3(-22.8f, 0.4f, 5f),
                title = "FIRE", body = "Для тепловізора — однакові. Колір йому байдужий, лише температура." });
            Add(new TrailerShot { dur = 5f, thermal = true, mode = Fire, pos = new Vector3(-23.3f, 1.3f, -0.4f), look = new Vector3(-24f, 0.45f, 2f),
                title = "Balls 40 °C", body = "Обидві кулі сорок градусів. Але блискуча «холодна» — бо віддзеркалює кімнату." });
            Add(new TrailerShot { dur = 5f, thermal = true, mode = Black, pos = new Vector3(-17.5f, 1.4f, -1.2f), look = new Vector3(-17.5f, 0.6f, 2.6f),
                title = "BLACK HOT", body = "За стіною і за склом — розпечені блоки. І нічого. Крізь стіни він не бачить." });
        }

        void SmokeIntro()
        {
            Add(new TrailerShot { dur = 4f, cut = true, pos = new Vector3(-14.3f, 1.65f, -0.3f), look = new Vector3(-9f, 1.1f, 2f),
                chapter = "2 · ДИМ", title = "Smoke", body = "Тепер — квартира в диму." });
            Add(new TrailerShot { dur = 4.5f, thermal = true, full = true, wipe = true, pos = new Vector3(-13.6f, 1.7f, -1.2f), look = new Vector3(-9.5f, 0.6f, 2.5f), fov = 60f,
                title = "FIRE MODE", body = "Вмикаємо — і маємо підозрюваних." });
        }

        void Suspects()
        {
            Add(new TrailerShot { dur = 4f, thermal = true, pos = new Vector3(-11f, 1.6f, -3.6f), look = BoundsCenter(soup),
                title = "Soup", body = "Сто шістдесят градусів. Це не людина. Це каструля, з якої все давно википіло." });
            Add(new TrailerShot { dur = 4f, thermal = true, pos = new Vector3(-10.8f, 1.5f, 0.2f), look = BoundsCenter(pizza),
                title = "Pizza", body = "Плоска, кругла, сімдесят градусів. Піца." });
            Add(new TrailerShot { dur = 4.5f, thermal = true, pos = new Vector3(-12.2f, 1.6f, 3.4f), look = P(mannequin, 1.1f),
                title = "Mannequin", body = "Манекен. Нагрівся від батареї. Дуже переконливий. Пульсу нуль." });
            Add(new TrailerShot { dur = 4.5f, thermal = true, pos = new Vector3(-7.6f, 2.35f, 3.9f), look = P(civilian, 0.6f),
                title = "FOUND", body = "А ось і справжня людина. Трохи ображена, що спершу ми перевірили піцу.", start = () => Invoke(nameof(PingNow), 1.5f) });
        }

        void Mirrors()
        {
            Vector3 at = new Vector3(-3f, 1.65f, 0.8f);
            Add(new TrailerShot { dur = 5.5f, cut = true, thermal = true, full = true, mode = Iron, pos = at, look = P(mirror), fov = 48f,
                chapter = "3 · ДЗЕРКАЛА БРЕШУТЬ", title = "Two firefighters", body = "Два пожежники? Один у кімнаті… а другий ходить усередині стіни?!" });
            Add(new TrailerShot { dur = 4.5f, thermal = true, mode = Iron, pos = at + new Vector3(0.8f, 0f, -0.6f), look = P(patrol, 1.1f), fov = 55f,
                title = "Reflection", body = "Ні. Полірований метал відбиває тепло, як дзеркало. Це просто Гері." });
        }

        void HotWall()
        {
            Add(new TrailerShot { dur = 3f, cut = true, pos = WallSpot, look = P(closetWall), tick = _fx.ClampWall,
                chapter = "4 · ГАРЯЧА СТІНА", title = "Wall", body = "Звичайна стіна." });
            Add(new TrailerShot { dur = 4.5f, thermal = true, full = true, wipe = true, mode = Iron, pos = WallSpot + new Vector3(0f, 0f, -1.2f), look = P(closetWall), fov = 60f, tick = _fx.ClampWall,
                title = "IRONBOW", body = "Звичайна стіна — майже сто градусів. Отже, за нею горить." });
            Add(new TrailerShot { dur = 5f, thermal = true, pos = new Vector3(14.6f, 1.6f, 6.0f), look = P(fire, 0.7f),
                title = "LOW SENS", body = "Відчиняємо — понад сто п'ятдесят градусів камера фарбує небезпеку кольором.", start = () => { if (closetDoor) closetDoor.SetOpen(true); } });
        }

        void CoolDown()
        {
            Add(new TrailerShot { dur = 2.3f, pos = new Vector3(14.4f, 1.5f, 5.9f), look = P(fire, 0.5f), tick = _fx.Spray,
                title = "Spray", body = "Гасимо вогонь, поливаємо стіну…" });
            Add(new TrailerShot { dur = 5.5f, thermal = true, mode = Iron, pos = WallSpot + new Vector3(0f, 0f, 1.2f), look = P(closetWall),
                title = "Cooling", body = "Вогонь загашено. Поливаємо стіну — і бачимо, як вона холоне.", tick = _fx.Hose });
        }

        void Range()
        {
            Vector3 both = Vector3.Lerp(P(dummy, 1f), P(furnace, 1f), 0.5f), side = RangeSpot + new Vector3(1.2f, 0f, 0.2f);
            Add(new TrailerShot { dur = 6f, cut = true, thermal = true, pos = RangeSpot, look = P(dummy, 1f),
                chapter = "5 · ДІАПАЗОН", title = "Palettes", body = "Одна людина — три палітри. Дані ті самі, фарби різні.",
                palette = t => new[] { Fire, Black, Iron }[Mathf.FloorToInt(t / 2f) % 3] });
            Add(new TrailerShot { dur = 5f, thermal = true, pos = side, look = both, fov = 62f,
                title = "AUTO", body = "Відчиняємо піч — автодіапазон розтягується, і людина зникає в сірому.", start = () => { if (furnaceDoor) furnaceDoor.SetOpen(true); } });
            Add(new TrailerShot { dur = 5f, thermal = true, mode = Iron, range = 3, manual = new Vector2(20f, 38f), pos = side, look = both, fov = 62f,
                title = "MANUAL", body = "Ручний діапазон від двадцяти до тридцяти восьми — і людина знову тут." });
        }

        void Snitch()
        {
            Transform steve = Find("Steve");
            var walk = steve ? steve.GetComponent<ScriptedWalk>() : null;
            Add(new TrailerShot { dur = 6.5f, cut = true, pos = new Vector3(-4.2f, 1.6f, -0.6f), look = new Vector3(-0.2f, 0.05f, -3.6f), follow = steve, fov = 50f,
                chapter = "6 · ТЕПЛОВІЗОР — СТУКАЧ", title = "Steve sneaks", body = "Навчальна тривога. Усі вийшли. Майже всі. Стів має інші плани.",
                start = () => { if (walk) walk.Begin(); } });
            Add(new TrailerShot { dur = 5.5f, thermal = true, full = true, wipe = true, mode = Fire, pos = new Vector3(0.5f, 1.45f, -3.5f), look = new Vector3(2.3f, 1.0f, -4.6f), fov = 45f,
                title = "Partition", body = "Тепловізор крізь перегородку не бачить. Стіва ніде немає… Але варто зазирнути збоку." });
        }

        void SnitchCaught()
        {
            Add(new TrailerShot { dur = 4.5f, cut = true, thermal = true, mode = Iron, pos = new Vector3(4.8f, 1.6f, -2.4f), look = new Vector3(3.1f, 1.1f, -4.9f), follow = Find("Steve"),
                title = "Steve", body = "Попався, Стіве. З гарячим бутербродом." });
            Add(new TrailerShot { dur = 4.5f, thermal = true, mode = Iron, pos = new Vector3(10f, 1.5f, -1.6f), look = BoundsCenter(Find("Cushion_Warm")),
                title = "Cushion", body = "Два порожні стільці. Але на одному хтось сидів хвилину тому." });
            Add(new TrailerShot { dur = 4.5f, thermal = true, mode = Iron, pos = new Vector3(9.3f, 1.35f, -2.6f), look = BoundsCenter(Find("Mug_GarysCoffee")), fov = 40f,
                title = "Coffee", body = "Гері каже, що кава свіжа. Двадцять два градуси, Гері." });
            Add(new TrailerShot { dur = 3.5f, thermal = true, pos = new Vector3(10.8f, 1.35f, -2.6f), look = BoundsCenter(Find("Kettle_Fresh")), fov = 40f,
                title = "Kettle", body = "Ось це — свіже." });
        }

        void BehindMe()
        {
            Vector3 me = new Vector3(-1.0f, 1.65f, 3.0f);
            Add(new TrailerShot { dur = 5f, cut = true, thermal = true, full = true, mode = Iron, pos = me, look = new Vector3(-0.8f, 1.3f, 7.8f), fov = 45f,
                title = "Behind me", body = "Просто дивлюся в металеву панель… стоп. Хто це стоїть у мене за спиною?" });
            Add(new TrailerShot { dur = 3f, thermal = true, full = true, mode = Iron, pos = me + new Vector3(0.1f, 0f, 0.3f), look = P(Find("Sneaky_Buddy"), 1.5f), fov = 55f,
                title = "BOO", body = "БУ!" });
        }

        void Outro()
        {
            Add(new TrailerShot { dur = 6f, black = true, punch = true, cut = true, pos = RangeSpot, look = P(dummy, 1f),
                title = "FLAME & BLAME", body = "Шукайте людей. Не піцу.\n\nR — ще раз" });
        }
    }
}
