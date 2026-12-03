namespace PatiPatlatma.Arena.AI
{
    /// <summary>Bot seviyesi (referans: DIFF). Düşünme aralığı, hata payı, saldırganlık ve taktik bayrakları.</summary>
    public sealed class Difficulty
    {
        public readonly string Name;
        public readonly float ThinkMin, ThinkMax, Mistake, Late, Aggr, BombP, Pup;
        public readonly bool Timed, Trap, Kick, AvoidCurse;

        private Difficulty(string name, float tMin, float tMax, float mistake, float late, float aggr, float bombP,
            bool smart, float pup)
        {
            Name = name; ThinkMin = tMin; ThinkMax = tMax; Mistake = mistake; Late = late; Aggr = aggr; BombP = bombP;
            Timed = Trap = Kick = AvoidCurse = smart; Pup = pup;
        }

        public static readonly Difficulty[] All =
        {
            new("Kolay", .35f, .6f, .25f, .9f, .15f, .5f, false, .5f),
            new("Normal", .16f, .32f, .08f, 1.4f, .5f, .8f, false, .7f),
            new("Zor", .07f, .16f, .03f, 9f, .6f, .9f, true, .85f),
            new("Usta", .03f, .08f, 0f, 9f, .8f, 1f, true, .95f),
        };

        public static Difficulty Get(int i) => All[UnityEngine.Mathf.Clamp(i, 0, All.Length - 1)];
    }
}
