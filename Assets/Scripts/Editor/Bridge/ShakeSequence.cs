using FlameAndBlame.Pass;

namespace FlameAndBlame.EditorTools
{
    public class ShakeSequence : EditorTask
    {
        readonly PassController _pass;
        readonly int _count;
        readonly float _interval;
        readonly bool _same;
        int _done;

        public ShakeSequence(PassController pass, int count, float interval, bool same)
        {
            _pass = pass;
            _count = count;
            _interval = interval;
            _same = same;
        }

        protected override void Tick()
        {
            if (!_pass || _done >= _count) { Stop(); return; }
            Next += _interval;
            _pass.TryShake(_same || _done % 2 == 0 ? ShakeSide.Left : ShakeSide.Right);
            _done++;
        }
    }
}
