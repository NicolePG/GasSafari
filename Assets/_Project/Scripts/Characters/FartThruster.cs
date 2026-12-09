using System;
using GasSafari.Core;
using GasSafari.Input;
using GasSafari.Raft;
using GasSafari.Team;
using UnityEngine;

namespace GasSafari.Characters
{
    // Toque y ráfaga con puntería (docs/02 §2-3). La fuerza entra a la balsa por RaftController.ApplyThrust.
    [RequireComponent(typeof(PlayerAvatar), typeof(PlayerSeat), typeof(GasTank))]
    public class FartThruster : MonoBehaviour, ISyncMember
    {
        [SerializeField] private BalanceConfig balance;

        private PlayerAvatar avatar;
        private PlayerSeat seat;
        private GasTank gas;
        private byte lastFartPresses;
        private bool pressing;
        private float pressTime;
        private float coughTimer;
        // Tras recuperar CanFart con el botón aún pulsado, no empezar una ráfaga hasta soltarlo.
        private bool waitForRelease;
        private bool drivePress;
        private bool centeredThrust;
        private float driveMultiplier = 1f;
        public FartDelivery Delivery { get; private set; }
        private BlastBonus blastBonus;

        public bool IsBlasting { get; private set; }
        // Botón de pedo pulsado que aún no es ráfaga (el toque sale al soltar): FartJuice lo anticipa al instante.
        public bool IsPressing => pressing && !IsBlasting;
        public bool IsCoughing => coughTimer > 0f;
        // La máquina de estados lo apaga mientras carga, se agarra o está fuera de la balsa.
        public bool CanFart { get; set; } = true;
        public Vector3 ThrustDirection { get; private set; }

        // tipo, impulso aplicado, multiplicador de sync (> 1 si este pedo completó un grupo).
        public event Action<FartType, float, float> Farted;
        public event Action Coughed;

        internal void ApplyReplicaState(bool blasting, Vector3 direction)
        {
            IsBlasting = blasting;
            ThrustDirection = direction;
        }

        internal void ReplayFart(FartType type, float multiplier) => Farted?.Invoke(type, 0f, multiplier);
        internal void ReplayCough() => Coughed?.Invoke();

        private void Awake()
        {
            avatar = GetComponent<PlayerAvatar>();
            seat = GetComponent<PlayerSeat>();
            gas = GetComponent<GasTank>();
            Delivery = new FartDelivery(seat, balance);
        }

        private void Update()
        {
            var cmd = avatar.Command;
            int newPresses = PlayerCommand.NewPresses(cmd.FartPresses, lastFartPresses);
            lastFartPresses = cmd.FartPresses;

            if (!seat.IsSeated)
            {
                CancelPress();
                return;
            }

            float drive = cmd.DriveWithMove && !cmd.FartHeld && newPresses == 0 ? cmd.Swim.y : 0f;
            centeredThrust = Mathf.Abs(drive) > 0.1f && !cmd.HoldHeld;
            driveMultiplier = centeredThrust && drive > 0f ? balance.keyboardForwardMultiplier : 1f;
            bool held = cmd.FartHeld || centeredThrust;
            UpdateAim(cmd.Aim, centeredThrust ? drive : 0f);

            if (coughTimer > 0f)
            {
                coughTimer -= Time.deltaTime;
                CancelPress();
                return;
            }
            if (!CanFart)
            {
                CancelPress();
                waitForRelease = true;
                return;
            }
            if (waitForRelease)
            {
                waitForRelease = held;
                return;
            }

            if (!pressing)
            {
                if (held)
                {
                    pressing = true;
                    pressTime = 0f;
                    drivePress = centeredThrust;
                    if (drivePress)
                        StartBlast();
                }
                else if (newPresses > 0)
                {
                    // Pulsó y soltó entre dos frames.
                    Puff();
                }
                return;
            }

            pressTime += Time.deltaTime;
            if (!IsBlasting && pressTime >= balance.puffMaxPressTime)
                StartBlast();

            if (held)
                return;

            bool wasBlasting = IsBlasting || drivePress;
            CancelPress();
            if (!wasBlasting)
                Puff();
        }

        private void FixedUpdate()
        {
            if (!IsBlasting)
                return;
            // Cayó al agua entre el último Update y este paso físico.
            if (!seat.IsSeated)
            {
                CancelPress();
                return;
            }

            float needed = balance.blastCostPerSecond * Time.fixedDeltaTime;
            float used = gas.Drain(needed);
            if (used <= 0f)
            {
                CancelPress();
                Cough();
                return;
            }

            float multiplier = blastBonus.Consume(Time.fixedDeltaTime);
            Delivery.Push(ThrustDirection, avatar.Character.blastForce * driveMultiplier * multiplier * (used / needed),
                ForceMode.Force, centeredThrust);
        }

        // Un grupo de sync creció después de este pedo.
        public void ApplySyncTopUp(FartType type, float baseImpulse, float from, float to)
        {
            if (!seat.IsSeated)
                return;
            if (type == FartType.Blast)
            {
                if (IsBlasting)
                    blastBonus.Start(to, balance.syncBlastBonusTime);
                return;
            }
            Delivery.Push(ThrustDirection, (to - from) * baseImpulse, ForceMode.Impulse, centeredThrust);
        }

        private void UpdateAim(float aim, float drive)
        {
            // Aim positivo gira la balsa a la derecha desde cualquier asiento.
            float yaw = -Mathf.Clamp(aim, -1f, 1f) * balance.maxAimAngle;
            seat.AimOffset = yaw;
            var direction = seat.InwardDirection;
            if (drive != 0f)
                direction = Vector3.ProjectOnPlane(seat.Raft.transform.forward, Vector3.up).normalized * Mathf.Sign(drive);
            ThrustDirection = Quaternion.AngleAxis(yaw, Vector3.up) * direction;
        }

        // Pedo instantáneo (toque o cargado). Sin gas suficiente, tose.
        public bool FireImpulse(FartType type, float impulse, float cost)
        {
            if (!seat.IsSeated || IsCoughing)
                return false;
            if (!gas.TrySpend(cost))
            {
                Cough();
                return false;
            }
            float multiplier = Delivery.RegisterSync(this, type, impulse);
            float total = impulse * multiplier;
            Delivery.Push(ThrustDirection, total, ForceMode.Impulse);
            Notify(type, total, multiplier);
            return true;
        }

        private void Puff() => FireImpulse(FartType.Puff, avatar.Character.puffImpulse, balance.puffCost);

        private void StartBlast()
        {
            if (gas.IsEmpty)
            {
                CancelPress();
                Cough();
                return;
            }
            IsBlasting = true;
            float force = avatar.Character.blastForce * driveMultiplier;
            float multiplier = Delivery.RegisterSync(this, FartType.Blast, force);
            if (multiplier > 1f)
                blastBonus.Start(multiplier, balance.syncBlastBonusTime);
            Notify(FartType.Blast, force * multiplier, multiplier);
        }

        private void Notify(FartType type, float impulse, float multiplier)
        {
            Farted?.Invoke(type, impulse, multiplier);
            GameEvents.RaiseFart(avatar, type, impulse);
        }

        private void Cough()
        {
            coughTimer = balance.emptyCoughTime;
            Coughed?.Invoke();
            GameEvents.RaiseFartFailed(avatar);
        }

        private void CancelPress()
        {
            pressing = false;
            drivePress = false;
            IsBlasting = false;
            blastBonus.Clear();
        }
    }
}
