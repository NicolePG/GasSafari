using System;
using UnityEngine;

namespace GasSafari.Core
{
    // Tabla maestra de docs/02 §14. Los valores viven en el asset, no en el código.
    [CreateAssetMenu(menuName = "Gas Safari/Balance Config", fileName = "BalanceConfig")]
    public class BalanceConfig : ScriptableObject
    {
        [Serializable]
        public struct SeatLayout
        {
            public float[] angles;
        }

        [Header("Balsa")]
        public float raftBaseMass;
        public float raftRadius;
        public float floatDepthRange;
        public float buoyancyPerPoint;
        public float poppedFactor;
        public float waterDrag;
        public float waterAngularDrag;
        public float airDrag;
        public float airAngularDrag;
        public Vector3 centerOfMassOffset;
        public float seatTiltFactor;
        [Tooltip("Grados")] public float capsizeAngle;
        public float capsizeTime;
        [Tooltip("Grados: desde aquí actúa el par de enderezado (solo en el agua)")] public float rightingStartAngle;
        [Tooltip("rad/s² por radián de inclinación sobre rightingStartAngle")] public float rightingStrength;
        [Tooltip("m/s: velocidad horizontal máxima en el agua")] public float maxWaterSpeed;

        [Header("Pedos y gas")]
        public float puffMaxPressTime;
        public float puffCost;
        public float blastCostPerSecond;
        [Min(1f)] public float keyboardForwardMultiplier = 1f;
        public float chargedCost;
        public float chargedImpulseMin;
        public float chargedImpulseMax;
        public float chargeTimeMin;
        public float chargeTimeMax;
        public float emptyCoughTime;

        [Header("Asientos y puntería")]
        [Tooltip("Grados")] public float maxAimAngle;
        [Tooltip("Grados por segundo")] public float seatMoveSpeed;
        [Tooltip("Grados")] public float minSeatSeparation;
        [Tooltip("Ángulos iniciales (docs/02 §2). Índice 0 = 1 jugador")] public SeatLayout[] startSeatAngles;

        [Header("Sincronía y equipo")]
        [Tooltip("Por defecto; la dificultad activa lo reemplaza")] public float syncWindow;
        [Tooltip("Índice = jugadores en el grupo")] public float[] syncMultipliers;
        [Tooltip("Índice = jugadores en el grupo")] public float[] syncMeterGain;
        public float syncBlastBonusTime;
        public float teamMeterMax;

        [Header("Súper Pedo")]
        public float superFartWindow;
        public float superFartForward;
        public float superFartUp;
        public float superFartSlowMoScale;
        public float superFartSlowMoDuration;

        [Header("Daño, caídas y reaparición")]
        [Tooltip("Velocidad de impacto (m/s) sobre la que un golpe revienta una cámara (valor de Normal; cada dificultad tiene la suya, docs/06 §3)")]
        public float chamberDamageSpeed;
        [Tooltip("Segundos que tarda en hundirse sin cámaras (docs/02 §8)")] public float sinkDuration;
        [Tooltip("Velocidad de impacto (m/s, componente contra la superficie) sobre la que cae quien no está agarrado (docs/02 §9). " +
                 "Antes knockoffImpulse = 12 N·s, que con una balsa de 21 kg equivalía a solo 0.6 m/s")]
        public float knockoffSpeed;
        public float swimSpeed;
        [Tooltip("Distancia máxima al borde para subir (docs/02 §9)")] public float climbReach;
        public float autoRespawnTime;
        [Tooltip("Gas al reaparecer solo tras caer (docs/02 §9)")] public float respawnGasFraction;
        public float respawnFade;

        [Header("Cocodrilos del primer checkpoint")]
        [Min(0f)] public float crocodileSwimSpeed = 5.2f;
        [Min(0f)] public float crocodileChaseTime = 9f;
        [Min(0.5f)] public float crocodileBiteWarning = 0.7f;
        [Min(0f)] public float crocodileBiteBrake = 2.2f;
        public bool onlineCheckpointCrocodiles = true;

        [Header("Jefes de Historia: pulpo y dragón (PV-86, provisional)")]
        [Tooltip("Apagar solo si el jefe no es estable en línea (último recurso)")] public bool onlineStoryBosses = true;
        [Tooltip("Segundos de pelea antes de que el jefe se canse y abra el paso")] [Min(10f)] public float bossGiveUpTime = 120f;
        [Tooltip("m por delante de la balsa donde el jefe cierra el cauce")] [Min(12f)] public float bossArenaAhead = 26f;
        [Min(0f)] public float octopusMangoDamage = 6f;
        [Tooltip("Daño extra si otro animal acertó en la ventana de equipo")] [Min(0f)] public float octopusTeamBonus = 5f;
        [Min(0.2f)] public float octopusTeamWindow = 2f;
        [Min(0f)] public float octopusRamDamage = 3f;
        [Min(0.2f)] public float octopusRamCooldown = 1.2f;
        [Min(1)] public int octopusMangoCarry = 8;
        [Min(0.5f)] public float octopusMangoEvery = 2.5f;
        [Min(0.2f)] public float octopusThrowCooldown = 0.8f;
        [Min(1f)] public float octopusSweepEvery = 4.5f;
        [Min(0.5f)] public float octopusSweepWarning = 1.2f;
        [Tooltip("m/s de empuje lateral del tentáculo")] [Min(0f)] public float octopusSweepPush = 5f;
        [Min(0f)] public float dragonPuffDamage = 0.5f;
        [Min(0f)] public float dragonBlastDamage = 1.5f;
        [Min(0f)] public float dragonChargedDamage = 4f;
        [Tooltip("Daño por animal de un SYNC")] [Min(0f)] public float dragonSyncDamage = 5f;
        [Min(0f)] public float dragonSuperFartDamage = 20f;
        [Tooltip("Daño de una embestida fuerte de la balsa al dragón")] [Min(0f)] public float dragonRamDamage = 4f;
        [Min(5f)] public float dragonFartRange = 45f;
        [Min(1f)] public float dragonAttackEvery = 3.5f;
        [Min(0.5f)] public float dragonFireWarning = 1.4f;
        [Min(0.5f)] public float dragonDiveWarning = 1.2f;
        [Tooltip("m/s de empuje de la bola de fuego o la picada")] [Min(0f)] public float dragonHitPush = 4.5f;
        [Tooltip("m/s de velocidad que quita el golpe")] [Min(0f)] public float dragonHitBrake = 3f;

        [Header("Aire y pings")]
        public float airControlFactor;
        [Tooltip("Segundos en que 2+ jugadores deben marcar ¡Ahora! para la cuenta (docs/02 §11)")] public float pingNowWindow;
        [Tooltip("Segundos por número de la cuenta 3-2-1")] public float pingCountdownStep;
        [Tooltip("Segundos extra de ventana de sync en ¡YA!")] public float pingSyncBonus;
        [Tooltip("Fracción de gas bajo la que sale el ping Sin gas")] public float noGasPingThreshold;
        [Tooltip("Grados: aterrizaje torcido (docs/02 §15)")] public float landingTiltAngle;
        [Tooltip("Impulso de rebote al aterrizar torcido (docs/02 §15)")]
        public float landingBounceImpulse;

        [Header("Pasivas (docs/03)")]
        [Tooltip("Estrella del Show: segundos extra de ventana de sync")] public float showWindowBonus;
        [Tooltip("Estrella del Show: duración del bono")] public float showBonusDuration;
        [Tooltip("Botiquín: segundos manteniendo el botón")] public float medkitHoldTime;
        [Tooltip("Vista Alta: segundos de anticipación de avisos")] public float lookoutWarningLead;
        [Tooltip("Peso Pesado: factor de la componente lateral de corriente y viento")] public float heavyLateralFactor;
        [Tooltip("Corona Magnética: radio en m")] public float julienMagnetRadius;
        [Tooltip("Salto de Julien: distancia máxima fuera de la balsa en m")] public float julienJumpDistance;
        [Tooltip("Salto de Julien: vuelve solo si cae a esta distancia del borde")] public float julienJumpReturnDistance;
        [Tooltip("Salto de Julien: recarga en s")] public float julienJumpCooldown;
        [Tooltip("Salto de Julien: radio en m en que el aterrizaje se corrige hacia un power-up")] public float julienJumpSnapRadius;

        [Header("Sinergias (docs/03)")]
        [Tooltip("Honda de la Selva: velocidad al soltar el ancla")] public float slingReleaseMultiplier;
        [Tooltip("Terremoto: segundos máximos entre Rugido y Panzazo")] public float earthquakeWindow;
        [Tooltip("Terremoto: radio en m")] public float earthquakeRadius;
        [Tooltip("Fiesta Total: potencia del Súper Pedo")] public float partySuperFartPower;
        [Tooltip("Dúo Pesado: fuerza de los pedos")] public float heavyDuoForceMultiplier;
        [Tooltip("Dúo Pesado: duración en s")] public float heavyDuoDuration;
        [Tooltip("Dúo Pesado: ángulo máximo entre asientos")] public float heavyDuoMaxSeatAngle;

        [Header("Cámara (docs/02 §12)")]
        [Tooltip("Grados")] public float cameraTilt;
        [Tooltip("Balsa sola")] public float cameraDistanceMin;
        [Tooltip("Alguien en el agua")] public float cameraDistanceMax;
        [Tooltip("Segundos de anticipación")] public float cameraLookahead;
        [Tooltip("Metros extra a máxima velocidad")] public float cameraSpeedZoom;
        [Tooltip("Provisional: velocidad que se toma como máxima (la del Súper Pedo)")] public float cameraZoomSpeedReference;
        [Tooltip("Provisional: suavizado del zoom en segundos")] public float cameraZoomSmoothTime;
        public float cameraRaftWeight;
        public float cameraSwimmerWeight;
        [Tooltip("Provisional: fuerza de sacudida media (cámara reventada)")] public float shakeMedium;
        [Tooltip("Provisional: fuerza de sacudida fuerte (Súper Pedo)")] public float shakeStrong;
        public float pingCooldown;
    }
}
