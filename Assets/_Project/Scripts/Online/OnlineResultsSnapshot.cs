using System;
using GasSafari.Level;
using UnityEngine;

namespace GasSafari.Online
{
    [Serializable]
    public sealed class OnlineResultsSnapshot
    {
        [SerializeField] private float time;
        [SerializeField] private int stars;
        [SerializeField] private int mangos;
        [SerializeField] private int mangoTotal;
        [SerializeField] private int beans;
        [SerializeField] private bool firstTime;
        [SerializeField] private bool raftSunk;
        [SerializeField] private AwardResult[] awards;
        [SerializeField] private Vector3[] positions;
        [SerializeField] private Quaternion[] rotations;
        [SerializeField] private int culprit;
        [SerializeField] private int severity;

        public OnlineResultsSnapshot(LevelResults result)
        {
            time = result.Time;
            stars = result.Stars;
            mangos = result.Mangos;
            mangoTotal = result.MangoTotal;
            beans = result.Beans;
            firstTime = result.FirstTime;
            raftSunk = result.RaftSunk;
            awards = result.Awards.ToArray();
            positions = result.Replay?.Positions;
            rotations = result.Replay?.Rotations;
            culprit = result.Replay?.Culprit ?? -1;
            severity = result.Replay?.Severity ?? 0;
        }

        public LevelResults ToResults()
        {
            var result = new LevelResults
            {
                Time = time,
                Stars = stars,
                Mangos = mangos,
                MangoTotal = mangoTotal,
                Beans = beans,
                FirstTime = firstTime,
                RaftSunk = raftSunk
            };
            if (awards != null)
                result.Awards.AddRange(awards);
            if (positions != null && rotations != null && positions.Length >= 2 && positions.Length == rotations.Length)
                result.Replay = new ReplayClip(positions, rotations, culprit, severity);
            return result;
        }
    }
}
