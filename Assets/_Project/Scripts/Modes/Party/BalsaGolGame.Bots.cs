using GasSafari.Bots;
using GasSafari.Input;
using UnityEngine;

namespace GasSafari.Modes
{
    public partial class BalsaGolGame
    {
        private readonly bool[] botCrew = { true, true };
        private int attackingTeam;
        private float attackTime;
        private Vector3 attackStart;

        private void StartBotAttack(int team)
        {
            attackingTeam = team;
            attackTime = data.botAttackSeconds;
            attackStart = Flat(ball.Body.position);
        }

        private void UpdateBotAttack(float deltaTime)
        {
            if (!botCrew[0] || !botCrew[1])
                return;

            attackTime -= deltaTime;
            if (attackTime > 0f)
                return;

            var center = Flat(ball.Body.position);
            var shooting = (GoalPosition(1 - attackingTeam) - attackStart).normalized;
            float advance = Vector3.Dot(center - attackStart, shooting);
            int defender = 1 - attackingTeam;
            float defenderDistance = (center - Flat(teamRafts[defender].Body.position)).magnitude;
            float attackerDistance = (center - Flat(teamRafts[attackingTeam].Body.position)).magnitude;
            bool lostBall = defenderDistance + ball.Radius < attackerDistance;
            StartBotAttack(advance < data.ballStallDistance || lostBall ? defender : attackingTeam);
        }

        public override bool Drive(BotBrain bot, ref PlayerCommand command)
        {
            int index = IndexOf(bot.Avatar);
            if (index < 0 || !bot.Seat.IsSeated || !botCrew[teamOf[index]])
                return false;
            int team = teamOf[index];
            var position = Flat(teamRafts[team].Body.worldCenterOfMass);
            var delta = BotTarget(team, position, out bool shooting) - position;
            float speed = shooting ? data.botShotSpeed : Mathf.Min(data.botApproachSpeed, delta.magnitude);
            bool allowBlast = shooting || delta.sqrMagnitude > data.botApproachSpeed * data.botApproachSpeed;
            bot.DriveArena(ref command, delta.normalized, speed, allowBlast, data.botGasReserve);
            return true;
        }

        public override bool TryGetHeading(BotBrain bot, Vector3 raftPosition, out Vector3 heading)
        {
            int index = IndexOf(bot.Avatar);
            heading = index >= 0 ? (BotTarget(teamOf[index], Flat(raftPosition), out _) - Flat(raftPosition)).normalized : Vector3.zero;
            return heading != Vector3.zero;
        }

        private Vector3 BotTarget(int team, Vector3 position, out bool shooting)
        {
            var raft = teamRafts[team];
            var center = Flat(ball.Body.position);
            var toGoal = (GoalPosition(1 - team) - center).normalized;
            var rival = Flat(teamRafts[1 - team].Body.worldCenterOfMass);
            float reach = ball.Radius + raft.Radius;

            Vector3 target;
            shooting = false;
            if (botCrew[1 - team] && botCrew[team] && team != attackingTeam)
            {
                var enemyShot = (GoalPosition(team) - center).normalized;
                var side = ClearSide(center, enemyShot, position);
                target = InField(center + enemyShot * reach + side * data.botFlankDistance);
            }
            else
            {
                target = AttackTarget(center, toGoal, position, reach, out shooting);
            }

            return shooting ? target : AvoidRival(position, target, rival, raft.Radius + teamRafts[1 - team].Radius);
        }

        private Vector3 AttackTarget(Vector3 center, Vector3 toGoal, Vector3 position, float reach, out bool shooting)
        {
            var setup = InField(center - toGoal * (reach + 1f));
            // Junto a una banda, el punto ideal puede quedar fuera del agua. Usa el ángulo alcanzable.
            var shot = (center - setup).normalized;
            var offset = position - center;
            float behind = -Vector3.Dot(offset, shot);
            float across = Vector3.Cross(offset, shot).magnitude;
            // El error lateral de contacto desvía la pelota más que el rumbo de la balsa.
            shooting = behind >= reach * 0.55f && across <= 0.45f + behind * 0.04f;
            if (shooting)
                return center + shot * 0.5f;

            float clearance = reach + 1f;
            var side = ClearSide(center, shot, position);
            if (behind < clearance * 0.8f && across < clearance * 0.85f)
                return InField(center + side * clearance - shot * Mathf.Max(0f, behind));
            if (behind < clearance * 0.8f)
                return InField(setup + side * clearance);
            return setup;
        }

        private Vector3 AvoidRival(Vector3 position, Vector3 target, Vector3 rival, float clearance)
        {
            var path = target - position;
            var heading = path.normalized;
            var offset = rival - position;
            float ahead = Vector3.Dot(offset, heading);
            if (ahead <= 0f || ahead > path.magnitude + clearance || Vector3.Cross(offset, heading).magnitude >= clearance)
                return target;
            return InField(rival + ClearSide(rival, heading, position) * (clearance + 0.75f));
        }

        private Vector3 ClearSide(Vector3 center, Vector3 direction, Vector3 position)
        {
            var side = Vector3.Cross(Vector3.up, direction);
            if (Vector3.Dot(position - center, side) < 0f)
                side = -side;
            // Si la banda no deja espacio para rodear, entra por el costado interior.
            var offset = side * data.botFlankDistance;
            return (InField(center + offset) - (center + offset)).sqrMagnitude <=
                (InField(center - offset) - (center - offset)).sqrMagnitude + 0.25f ? side : -side;
        }

        private Vector3 InField(Vector3 point)
        {
            point.x = Mathf.Clamp(point.x, -fieldHalf.x, fieldHalf.x);
            point.z = Mathf.Clamp(point.z, -fieldHalf.y, fieldHalf.y);
            return point;
        }

        private Vector3 GoalPosition(int team) => Flat(goals[team].transform.position);
    }
}
